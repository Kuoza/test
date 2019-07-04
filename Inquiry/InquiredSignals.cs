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

        public InquiredSignals(int[] Xl, int[] Yl, int[] Zl, int[] Xr, int[] Yr, int[] Zr, int[] H, int[] V, int[] H2)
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
                    case 9: return Xl;
                    case 10: return Yl;
                    case 11: return Zl;
                    case 12: return Xr;
                    case 13: return Yr;
                    case 14: return Zr;
                    default: return null;
                }
            }
        }

        public int SigsCount
        {
            get { return 15; }
        }
    }
}
