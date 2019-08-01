using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class InquiredSignals
    {
        public int[] Xl { get; set; }
        public int[] Yl { get; set; }
        public int[] Zl { get; set; }
        public int[] Xr { get; set; }
        public int[] Yr { get; set; }
        public int[] Zr { get; set; }
        public int[] H { get; set; }
        public int[] V { get; set; }
        public int[] H2 { get; set; }

        public int[] Xl2 { get; set; }
        public int[] Yl2 { get; set; }
        public int[] Zl2 { get; set; }
        public int[] Xr2 { get; set; }
        public int[] Yr2 { get; set; }
        public int[] Zr2 { get; set; }

        public int Length
        {
            get { return Xl.Length;  }
        }

        /// <summary>
        /// Пустой конструктор. Никакой инициализации
        /// </summary>
        public InquiredSignals()
        { }

        public InquiredSignals(int[] Xl, int[] Yl, int[] Zl, int[] Xr, int[] Yr, int[] Zr, int[] H, int[] V, int[] H2,
            int[] Xl2, int[] Yl2, int[] Zl2, int[] Xr2, int[] Yr2, int[] Zr2)
        {
            this.Xl = Xl;
            this.Yl = Yl;
            this.Zl = Zl;
            this.Xr = Xr;
            this.Yr = Yr;
            this.Zr = Zr;
            this.H = H;
            this.V = V;
            this.H2 = H2;

            this.Xl2 = Xl2;
            this.Yl2 = Yl2;
            this.Zl2 = Zl2;
            this.Xr2 = Xr2;
            this.Yr2 = Yr2;
            this.Zr2 = Zr2;
        }

        /// <summary>
        /// Создание массивов сигналов заданной длины
        /// </summary>
        /// <param name="Length"></param>
        public InquiredSignals(long length)
        {
            Xl = new int[length];
            Yl = new int[length];
            Zl = new int[length];
            Xr = new int[length];
            Yr = new int[length];
            Zr = new int[length];
            H = new int[length];
            V = new int[length];
            H2 = new int[length];
            Xl2 = new int[length];
            Yl2 = new int[length];
            Zl2 = new int[length];
            Xr2 = new int[length];
            Yr2 = new int[length];
            Zr2 = new int[length];
        }

        public InquiredSignals Clone()
        {
            return new InquiredSignals(
                this.Xl.Clone() as int[], this.Yl.Clone() as int[], this.Zl.Clone() as int[],
                this.Xr.Clone() as int[], this.Yr.Clone() as int[], this.Zr.Clone() as int[],
                this.H.Clone() as int[], this.V.Clone() as int[], this.H2.Clone() as int[],
                this.Xl2.Clone() as int[], this.Yl2.Clone() as int[], this.Zl2.Clone() as int[],
                this.Xr2.Clone() as int[], this.Yr2.Clone() as int[], this.Zr2.Clone() as int[]
                );
        }

        public int[] this[int index]
        {
            get
            {
                switch (index)
                {
                    case 0: return Xl; 
                    case 1: return Yl; 
                    case 2: return Zl;
                    case 3: return Xr;
                    case 4: return Yr;
                    case 5: return Zr;
                    case 6: return H;
                    case 7: return V;
                    case 8: return H2;

                    case 9: return Xl2;
                    case 10: return Yl2;
                    case 11: return Zl2;
                    case 12: return Xr2;
                    case 13: return Yr2;
                    case 14: return Zr2;
                    default: return null;
                }
            }
        }

        public int SigsCount
        {
            get { return 15; }
        }

        public bool LDataMissing(long i)
        {
            if (i < 0 || i >= this.Length) return true;
            return Xl[i] == 0 && Yl[i] == 0 && Zl[i] == 0;
        }

        public bool RDataMissing(long i)
        {
            if (i < 0 || i >= this.Length) return true;
            return Xr[i] == 0 && Yr[i] == 0 && Zr[i] == 0;
        }

        public void markMissingStrokes(string skipName, long count = 0)
        {
            // all length by default
            if (count == 0) count = this.Length;

            for (long i = 0; i < count; i++)
            {
                if (skipName == "L")
                {
                    if (this.LDataMissing(i))
                    {
                        this.Xl2[i] = -1;
                        this.Yl2[i] = -1;
                        this.Zl2[i] = -1;
                    }
                } else if (skipName == "R")
                {
                    if (this.RDataMissing(i))
                    {
                        this.Xr2[i] = -1;
                        this.Yr2[i] = -1;
                        this.Zr2[i] = -1;
                    }
                }
            }
        }
    }
}
