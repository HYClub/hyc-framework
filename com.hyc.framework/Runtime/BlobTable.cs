// =============================================================================
//  HYC Framework · 运行期配置表（Blob 支撑）
//
//  ⚠️ 为什么表里放一个 class（Storage）而不是三个裸字段：
//    ConfigBlobTable 是 struct，`ConfigRegistry.Register(table)` 存的是**值拷贝**。
//    早期实现把 BlobAssetReference + 两个 NativeHashMap 直接放字段里，结果是：
//      · Clear() 释放了注册表里那份拷贝；
//      · 调用方手里的副本仍认为自己有效（IsValid 只看指针非空）；
//      · 调用方再 Dispose ⇒ 对同一块 NativeHashMap **二次释放**（原生内存崩），
//        或先撞上 Entities 的 "BlobAssetReference is not valid"。
//    现在所有副本**共享同一个 Storage**：谁先 Dispose 谁真正释放，其余副本立刻
//    变 IsValid=false、查询返回安全默认值、Dispose 变 no-op。契约写进
//    Documentation~/99-Blob-与数据约定.md。
// =============================================================================
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;

namespace HYC.Framework.Config
{
    /// <summary>
    /// Generic, Blob-backed config table for one row type <typeparamref name="TRow"/>.
    /// Generated Cfg structs are blittable; the pipeline bakes a
    /// <see cref="BlobAssetReference{T}"/> whose root holds an array of rows plus a
    /// <see cref="NativeHashMap{long,int}"/> id→index index. Runtime lookups are
    /// allocation-free.
    ///
    /// <para><b>生命周期</b>：所有副本共享同一份 <see cref="Storage"/>（引用类型）。
    /// Dispose 幂等：任意一份副本释放后，其它副本的 <see cref="IsValid"/> 立刻为 false，
    /// 查询走安全默认值，再次 Dispose 不会二次释放原生内存。</para>
    /// </summary>
    public unsafe struct ConfigBlobTable<TRow> : System.IDisposable
        where TRow : unmanaged
    {
        /// <summary>所有副本共享的底层存储（引用类型，故副本之间"看到"同一个释放状态）。</summary>
        private sealed class Storage
        {
            public BlobAssetReference<BlobRoot<TRow>> Ref;
            public NativeHashMap<long, int> Index;
            public NativeHashMap<long, int> Secondary;
            public bool Disposed;
            /// <summary>是否由本表负责释放 Blob：Build 自己建的 blob 才归它；FromBlob 传来的 blob 归调用方。</summary>
            public bool OwnsRef;
        }

        private Storage _s;

        public bool IsValid => _s != null && !_s.Disposed && _s.Ref.IsCreated;

        public static ConfigBlobTable<TRow> Build(IEnumerable<TRow> rows, IEnumerable<KeyValuePair<long, int>> explicitIndex = null)
        {
            var list = new List<TRow>();
            foreach (var r in rows) list.Add(r);

            var builder = new BlobBuilder(Allocator.Temp);
            ref var root = ref builder.ConstructRoot<BlobRoot<TRow>>();
            var arr = builder.Allocate(ref root.Rows, list.Count);
            for (int i = 0; i < list.Count; i++) arr[i] = list[i];
            var asset = builder.CreateBlobAssetReference<BlobRoot<TRow>>(Allocator.Persistent);
            builder.Dispose();

            var index = new NativeHashMap<long, int>(list.Count, Allocator.Persistent);
            for (int i = 0; i < list.Count; i++) index.TryAdd(i, i);
            if (explicitIndex != null)
            {
                foreach (var kv in explicitIndex) index[kv.Key] = kv.Value;
            }
            var secondary = new NativeHashMap<long, int>(0, Allocator.Persistent);
            return new ConfigBlobTable<TRow>
            {
                _s = new Storage { Ref = asset, Index = index, Secondary = secondary, OwnsRef = true },
            };
        }

        /// <summary>
        /// 从已构建/已读取的 BlobAssetReference 构造表（不重建 Blob，仅重建索引）。
        /// 运行时从 .blob 文件 TryRead 后使用。
        /// </summary>
        /// <param name="blobRef">已读取的 Blob 引用（根为 <see cref="BlobRoot{T}"/>）。</param>
        /// <param name="idSelector">从行提取 ID 的函数；为 null 时按行序 0..n-1 建索引。</param>
        public static ConfigBlobTable<TRow> FromBlob(BlobAssetReference<BlobRoot<TRow>> blobRef,
            System.Func<TRow, long> idSelector = null,
            IEnumerable<KeyValuePair<long, int>> explicitIndex = null)
        {
            var count = blobRef.IsCreated ? blobRef.Value.Rows.Length : 0;
            var index = new NativeHashMap<long, int>(count, Allocator.Persistent);
            for (var i = 0; i < count; i++)
            {
                var key = idSelector != null ? idSelector(blobRef.Value.Rows[i]) : i;
                if (key != 0)
                    index.TryAdd(key, i);
            }
            if (explicitIndex != null)
            {
                foreach (var kv in explicitIndex) index[kv.Key] = kv.Value;
            }
            var secondary = new NativeHashMap<long, int>(0, Allocator.Persistent);
            return new ConfigBlobTable<TRow>
            {
                _s = new Storage { Ref = blobRef, Index = index, Secondary = secondary, OwnsRef = false },
            };
        }

        public int Count => IsValid ? _s.Ref.Value.Rows.Length : 0;

        public bool TryGet(long id, out TRow value)
        {
            value = default;
            if (!IsValid) return false;
            int idx;
            if (_s.Index.TryGetValue(id, out idx) && idx >= 0 && idx < _s.Ref.Value.Rows.Length)
            {
                value = _s.Ref.Value.Rows[idx];
                return true;
            }
            return false;
        }

        /// <summary>
        /// 按 id 取行序（走 Id 索引，不拷行）。供 <see cref="ConfigRegistry"/> 的 ref 访问与存在性判断使用。
        /// 找不到 / 越界返回 false（<paramref name="index"/> = -1）。
        /// </summary>
        public bool TryGetIndex(long id, out int index)
        {
            index = -1;
            if (!IsValid) return false;
            if (!_s.Index.TryGetValue(id, out var idx)) return false;
            if ((uint)idx >= (uint)_s.Ref.Value.Rows.Length) return false;
            index = idx;
            return true;
        }

        public TRow Get(long id)
        {
            TryGet(id, out TRow value);
            return value;
        }

        /// <summary>
        /// 按<b>行序</b>取一行（不走 Id 索引）。
        /// 供需要遍历全表的调用方使用：相比直接暴露 <see cref="BlobArray{T}"/>，它返回的是值拷贝，
        /// 调用方不会触发「Blob 数组只能按 ref 访问」的分析器约束（EA0001）。
        /// </summary>
        public bool TryGetRowAt(int index, out TRow value)
        {
            value = default;
            if (!IsValid) return false;
            if ((uint)index >= (uint)_s.Ref.Value.Rows.Length) return false;
            value = _s.Ref.Value.Rows[index];
            return true;
        }

        public BlobArray<TRow> Rows => IsValid ? _s.Ref.Value.Rows : default;

        /// <summary>
        /// 底层 Blob 引用的值拷贝（同程序集内部通道，非公开 API）——供
        /// <see cref="ConfigRegistry"/> 的取行助手经 <c>BlobAssetReference.Value</c> 指针派生链拿行 ref：
        /// ref 形参派生的返回 ref 只能绑 ref local（CS8347/CS8168），字典取出的表做不到，
        /// 必须改从指针派生（<c>Value</c> 与 BlobArray 索引器均为
        /// <c>UnsafeUtility.AsRef/ArrayElementAsRef(void*)</c> 实现，Blobs.cs 源码实证）。
        /// </summary>
        internal BlobAssetReference<BlobRoot<TRow>> BlobRef => _s != null ? _s.Ref : default;

        /// <summary>
        /// 释放底层 Blob 与两个索引表。<b>幂等</b>：副本共享同一 Storage，第二次调用是 no-op，
        /// 不会二次释放原生内存（曾经因为这件事在宿主里出现过 "not valid" 崩溃）。
        /// </summary>
        public void Dispose()
        {
            var s = _s;
            if (s == null || s.Disposed) return;
            s.Disposed = true;

            // FromBlob 传进来的 blob 由调用方释放（样例里的 `using var blob` 就是这个约定），
            // 这里只管自己 Build 出来的 blob 与两索引表。
            if (s.OwnsRef && s.Ref.IsCreated) s.Ref.Dispose();
            if (s.Index.IsCreated) s.Index.Dispose();
            if (s.Secondary.IsCreated) s.Secondary.Dispose();
        }
    }

    public struct BlobRoot<TRow> where TRow : unmanaged
    {
        public BlobArray<TRow> Rows;
    }
}
