using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Karst
{
    public class ShiftedBuffer
    {
        /// <summary>
        /// Длина массивов, вместимость
        /// </summary>
        public int Capacity = 100 * 60 * 8;      // 10 мин.

        /// <summary>
        /// Длина просмотра
        /// </summary>
        public int Length = 100 * 60 * 3;   // 3 мин.
        
        public int Index { get; set; }

        public ShiftedBuffer()
        {
            Index = 0;
        }

        public virtual event EventHandler DataReceived;

    }
}
