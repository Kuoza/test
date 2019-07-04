using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class CombinedSignals
    {
        AccelInquiry Al;
        AccelInquiry Ar;
        HVInquiry HV;

        public long iAl, iAr, iHV;

        /// <summary>
        /// Эффективный индекс, до которого добрались все опрашиватели
        /// </summary>
        public long effIndex { get; set; }

        /// <summary>
        /// Событие возбуждается при изменении эффективного индекса
        /// </summary>
        public event EventHandler DataReceived;

        /// <summary>
        /// Собтыие возбуждается при поступлении любых новых данных
        /// </summary>
        public event EventHandler AnyDataReceived;

        /// <summary>
        /// Время между ближайшими индексами данных, мс
        /// </summary>
        public int Resolution
        {
            get { return Al.Resolution; }
        }

        /// <summary>
        /// Время начало опроса, соответствующее 0-му индексу
        /// </summary>
        public DateTime StartTime
        {
            get { return Al.StartTime; }
        }

        public DateTime GetIndexTime(long Index)
        {
            return Al.GetIndexTime(Index);
        }

        private Object thisLock = new Object();

        public CombinedSignals(AccelInquiry Al, AccelInquiry Ar, HVInquiry HV)
        {
            this.Al = Al;
            this.Ar = Ar;
            this.HV = HV;
            Al.DataReceived += Al_DataReceived;
            Ar.DataReceived += Ar_DataReceived;
            HV.DataReceived += HV_DataReceived;

            effIndex = 0;
        }

        void Al_DataReceived(object sender, EventArgs e)
        {
            iAl = Al.Index;

            ShiftIfPossible();

            // перерисовка, архивация
        }
        void Ar_DataReceived(object sender, EventArgs e)
        {
            iAr = Ar.Index;

            ShiftIfPossible();
        }

        void HV_DataReceived(object sender, EventArgs e)
        {
            iHV = HV.Index;

            ShiftIfPossible();
        }

        private void ShiftIfPossible()
        {
            bool IsNewData = false;
            lock (thisLock)
            {
                // НАЧАЛО - Неделимая операция
                long newIndex = Math.Min(Math.Min(iAl, iAr), iHV);
                //long newIndex = Math.Min(iAl, iAr);
                if (newIndex > effIndex)
                {
                    long shift = newIndex - effIndex;

                    // новый эффективный индекс
                    effIndex = newIndex;
                    IsNewData = true;
                }
                // ----- КОНЕЦ
            }
            // при изменении эффективного индекса - возбуждаем событие
            if (IsNewData)
                if (DataReceived != null) DataReceived(this, EventArgs.Empty);

            if (AnyDataReceived != null) AnyDataReceived(this, EventArgs.Empty);
        }

        /// <summary>
        /// Копирует copyLength элементов циклического массива в обычный массив, и дополянет обычный массив нулями до длины fullLength
        /// </summary>
        private void CopyZero(CycledArray<int> sourceArray, long sourceIndex, int[] destinationArray, long destinationIndex, long copyLength, long fullLength)
        {
            if (copyLength <= 0) copyLength = 0;
            else CycledArray<int>.Copy(sourceArray, sourceIndex, destinationArray, destinationIndex, copyLength);
            
            int clearLength = (int)(fullLength - copyLength);
            if (clearLength > 0)
                Array.Clear(destinationArray, (int)(copyLength + destinationIndex), clearLength);
        }

        public void FillArrays(long startIndex, long Length, InquiredSignals SigSet)
        {
            long c;
            // left
            c = Math.Min(Al.Index - startIndex, Length);
            CopyZero(Al.X, startIndex, SigSet.Xl, 0, c, Length);
            CopyZero(Al.Y, startIndex, SigSet.Yl, 0, c, Length);
            CopyZero(Al.Z, startIndex, SigSet.Zl, 0, c, Length);

            // fill Xl2-Yl2-Zl2 with zeros on that stage -- pass zero copyLength -- (they are recalculated later on end of skip cycle)
            CopyZero(Al.X, startIndex, SigSet.Xl2, 0, 0, Length);
            CopyZero(Al.Y, startIndex, SigSet.Yl2, 0, 0, Length);
            CopyZero(Al.Z, startIndex, SigSet.Zl2, 0, 0, Length);

            // right
            c = Math.Min(Ar.Index - startIndex, Length);
            CopyZero(Ar.X, startIndex, SigSet.Xr, 0, c, Length);
            CopyZero(Ar.Y, startIndex, SigSet.Yr, 0, c, Length);
            CopyZero(Ar.Z, startIndex, SigSet.Zr, 0, c, Length);

            // fill Xr2-Yr2-Zr2 with zeros on that stage -- pass zero copyLength -- (they are recalculated later on end of skip cycle)
            CopyZero(Ar.X, startIndex, SigSet.Xr2, 0, 0, Length);
            CopyZero(Ar.Y, startIndex, SigSet.Yr2, 0, 0, Length);
            CopyZero(Ar.Z, startIndex, SigSet.Zr2, 0, 0, Length);

            // Height and Speed
            c = Math.Min(HV.Index - startIndex, Length);
            CopyZero(HV.Hl, startIndex, SigSet.H, 0, c, Length);
            CopyZero(HV.V, startIndex, SigSet.V, 0, c, Length);
            CopyZero(HV.Hr, startIndex, SigSet.H2, 0, c, Length);
        }

        /// <summary>
        /// Заполняет переданные массивы сигналов актуальными данными
        /// </summary>
        /// <param name="SigSet"></param>
        public void FillArrays(InquiredSignals SigSet)
        {
            long SafeIndex = effIndex - SigSet.Length;
            if (SafeIndex < 0) SafeIndex += Al.X.Length;

            FillArrays(SafeIndex, SigSet.Length, SigSet);
        }

    }
}
