using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class CycledArray<T> : IList<T>
    {
        private T[] Data;

        private int Mask;

        public CycledArray(int Length)
        {
            Data = new T[Length];
            Mask = Length - 1;
        }

        public int Length { get { return Data.Length; } }

        public int IndexOf(T item)
        {
            throw new NotImplementedException();
        }

        public void Insert(int index, T item)
        {
            throw new NotImplementedException();
        }

        public void RemoveAt(int index)
        {
            throw new NotImplementedException();
        }

        //public T this[int index]
        //{
        //    get
        //    {
        //        return Data[index];
        //    }
        //    set
        //    {
        //        Data[index] = value;
        //    }
        //}

        public T this[int index]
        {
            get
            {
                return Data[index & Mask];
            }
            set
            {
                Data[index & Mask] = value;
            }
        }

        public T this[long index]
        {
            get
            {
                return Data[index & Mask];
            }
            set
            {
                Data[index & Mask] = value;
            }
        }

        public static void Copy(CycledArray<T> sourceArray, long sourceIndex, T[] destinationArray, long destinationIndex, long length)
        {
            sourceIndex = sourceIndex & sourceArray.Mask;

            long l1 = Math.Min(sourceIndex + length, sourceArray.Length);
            if (sourceIndex + length <= sourceArray.Length)
                l1 = length;
            else 
                l1 = sourceArray.Length - sourceIndex;            
            Array.Copy(sourceArray.Data, sourceIndex, destinationArray, destinationIndex, l1);

            // l1 elements copied, copy remained
            long l2 = length - l1;
            Array.Copy(sourceArray.Data, 0, destinationArray, destinationIndex + l1, l2);
        }

        public void Add(T item)
        {
            throw new NotImplementedException();
        }

        public void Clear()
        {
            throw new NotImplementedException();
        }

        public bool Contains(T item)
        {
            return Data.Contains(item);
        }

        public void CopyTo(T[] array, int arrayIndex)
        {
            Data.CopyTo(array, arrayIndex);
        }

        public int Count
        {
            get { return Length; }
        }

        public bool IsReadOnly
        {
            get { throw new NotImplementedException(); }
        }

        public bool Remove(T item)
        {
            throw new NotImplementedException();
        }

        public IEnumerator<T> GetEnumerator()
        {
            throw new NotImplementedException();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            throw new NotImplementedException();
        }
    }
}
