using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class StrokesRecognizer
    {
        private static double Sqr(double x)
        {
            return x * x;
        }

        /// <summary>
        ///  Temporary array for AssignStrokes to make calculations in double type
        /// </summary>
        private static double[] k1 = new double[10000];
        /// <summary>
        /// Made by Dima: Алгоритм выделения ударов.pas
        /// </summary>
        /// <param name="k0">Source array</param>
        /// <param name="destination"></param>
        private static void AssignStrokesAlgorithm(int[] k0, int[] destination, int Length, string debugLabel = "", long debugStartIndex = 0)
        {
            // safe length adjust
            if (k0.Length < Length)
            {
                Length = k0.Length;
            }
            // prepare resulting k1 array
            if (Length > k1.Length)
            {
                k1 = new double[Length];
            }
            else
            {
                Array.Clear(k1, 0, k1.Length);
            }
            int k1Length = Length;       // || destination.Length

            // points within 1.5 secs
            int m = (int)((1000 / App.Settings.Resolution) * App.Settings.StrokesAlgorithmWindow);
            double[] aTmpY2 = new double[Length];        // массив дл¤ коэф ассиметрии
            double[] aTmpY = new double[Length];         // массив дл¤ среднеквадратич значений
            double dt = 1.0 / m;                            // 1.0/колич точек окна (чтоб меньше делений в цикле)
            double sig_exc = 1.0 / Math.Sqrt(24.0 * m * (m - 2) / Sqr(m - 1) * (m - 3) / ((m + 3) * (m + 5)));   //1.0/дисперси¤ эксцесса
            double sig_ass = 1.0 / Math.Sqrt(6 * (m - 1) / ((m + 1) * (m + 3)));                       //1.0/дисперси¤ ассиметрии
            double[] nu = new double[5];
            double[] mu = new double[5];
            for (int j = 0; j <= Length - m; j++)
            {
                if (j == 0)
                {
                    for (int n = 0; n <= m - 1; n++)        // //считаем начальные моменты дл¤ первой точки по окну
                    {
                        double sqr2 = Sqr(k0[j + n]);
                        nu[1] = nu[1] + k0[j + n];
                        nu[2] = nu[2] + sqr2;
                        nu[3] = nu[3] + sqr2 * k0[j + n];
                        nu[4] = nu[4] + Sqr(sqr2);
                    }
                }
                else
                {   // пресчитываем моменты при сдвиге окна
                    double sqr1 = Sqr(k0[j - 1]);
                    double sqr2 = Sqr(k0[j + m - 1]);
                    nu[1] = nu[1] - k0[j - 1] + k0[j + m - 1];
                    nu[2] = nu[2] - sqr1 + sqr2;
                    nu[3] = nu[3] - sqr1 * k0[j - 1] + sqr2 * k0[j + m - 1];
                    nu[4] = nu[4] - Sqr(sqr1) + Sqr(sqr2);
                }
                //считаем центральные моменты через начальные
                mu[2] = nu[2] * dt - Sqr(nu[1] * dt);    //среднеквадратичное отклонение
                mu[3] = (nu[3] - (3 * nu[1] * nu[2] - 2 * Sqr(nu[1]) * nu[1] * dt) * dt) * dt;
                mu[4] = (nu[4] - (4 * nu[1] * nu[3] - (6 * Sqr(nu[1]) * nu[2] - 3 * Sqr(Sqr(nu[1])) * dt) * dt) * dt) * dt;
                double ass = 0;
                double exc = -3;
                if (mu[2] != 0 &&
                    // New condition is added to exlude wrong stokes on empty data
                    k0[j + m - 1] != 0 && k0[j] != 0
                    )
                {
                    exc = mu[4] / Sqr(mu[2]) - 3;        //коэффициент эксцесса
                    ass = mu[3] / (mu[2] * Math.Sqrt(mu[2]));   //коэффициент ассиметрии
                }
                aTmpY[j] = mu[2];  //запоминаем скз в массив чтоб потом снова не считать

                if ((exc * sig_exc <= 3) && (Math.Abs(ass * sig_ass) <= 3))     //  //занул¤ем, если похоже на случ. процесс с нормальным распред.
                {
                    k1[j] = 0;
                    aTmpY2[j] = 0;
                }
                else
                {
                    k1[j] = exc;
                    aTmpY2[j] = ass;
                }
            }

            //коррел¤ц функц по эксцесса и ассиметрии в окне
            double sum = 0;
            double delta = 0;
            for (int j = 0; j <= k1Length - m; j++)
            {
                if (j == 0)     // считаем первую точку по всему окну
                {
                    sum = 0;
                    for (int i = 0; i <= m - 1; i++)
                    {
                        sum = sum + k1[j + i] * aTmpY2[j + i];
                    }
                }
                else    //дл¤ след точек пересчитываем сдвига¤ окно
                {
                    sum = sum - delta * aTmpY2[j - 1] + k1[j + m - 1] * aTmpY2[j + m - 1];
                }
                delta = k1[j];    //сохр. знач. дл¤ след. шага цикла
                //среднеквадр. берем из сохраненного массива
                // из-за этого сдвига получается "акулий плавник", а должна быть "ракета"
                // k1[j] = Math.Sqrt(aTmpY[j]) * sum * dt;   //дисперсию умнож. на коррел¤ц. функц. эксцесса и ассиметрии
                k1[j] = Math.Sqrt(aTmpY[j + (int)Math.Round((double)m / 2)]) * sum * dt;   //дисперсию умнож. на коррел¤ц. функц. эксцесса и ассиметрии
            }

            //сдвигаем массив на m  (подсчет эксцесса сдвигает на m/2 и коррел¤ци¤ сдвигает еще на m/2)
            for (int j = Length - 1 - m; j >= 0; j--)
            {
                k1[j + m] = k1[j];
            }
            //заполн¤ем на обсчитанный хвост крайним значением
            for (int j = Length - 1; j >= Length - 1 - m; j--)
            {
                k1[j] = k1[j - m];
            }

            // DEBUG:
            int max = 0, jMax = -1;

            // Finally, move k1 to destination
            for (int j = 0; j < k1Length; j++)
            {
                // exlude first and last M points - cutting range effect
                if (j < m || j >= k1Length - m)
                {
                    destination[j] = 0;
                }
                else
                {   //чтоб не вылетало в Archive.cs при приведении к short
                    if ( k1[j] > short.MaxValue )
                        k1[j] = short.MaxValue;
                    if ( k1[j] < short.MinValue )
                        k1[j] = short.MinValue;

                    destination[j] = (int)k1[j];

                    // DEBUG: found max
                    if (destination[j] > App.Settings.AccelWarningLevel)
                    {
                        if (Math.Abs(destination[j]) > max || jMax < 0)
                        {
                            max = Math.Abs(destination[j]);
                            jMax = j;
                        }
                    }
                    else if (jMax >= 0)
                    {
                        AccelInquiry inquirer = (debugLabel[1] == 'L') ? App.AccelInquiryL : App.AccelInquiryR;
                        CycledArray<int> Harray = (debugLabel[1] == 'L') ? App.HVInquiry.Hl : App.HVInquiry.Hr;
                        //DateTime maxDt = inquirer.GetIndexTime(debugStartIndex + j);
                        DateTime maxDt = inquirer.GetIndexTime(debugStartIndex + jMax); //1.0.0.26
                        double h = (double)Harray[App.HVInquiry.GetActualIndex(maxDt)] / 1000;

                        App.Logger.Log("AssignStrokes: " + debugLabel, String.Format(
                            "Max={0}, j={1}, at={2}, Hsk={3}, Stage={4}, Vsk={5}",
                            max, jMax,
                            maxDt,
                            h,
                            HVInquiry.GetStageNum(h),
                            (double)App.HVInquiry.V[App.HVInquiry.GetActualIndex(maxDt)] / 100
                            ));
                        max = 0;
                        jMax = -1;
                    }
                }
            }
        }

        /// <summary>
        /// Just copies k0 to destination - NO Processing
        /// </summary>
        /// <param name="k0"></param>
        /// <param name="destination"></param>
        public static void AssignStrokesPlaceholder(int[] k0, int[] destination, int Length, string debugLabel = "", long debugStartIndex = 0)
        {
            // Finally, move k0 to destination
            for (int j = 0; j < Length; j++)
            {
                destination[j] = (int)k0[j];
            }
        }

        /// <summary>
        /// Storkes assignment manager
        /// </summary>
        /// <param name="k0"></param>
        /// <param name="destination"></param>
        /// <param name="Length"></param>
        /// <param name="debugLabel"></param>
        /// <param name="debugStartIndex"></param>
        public static void AssignStrokes(int[] k0, int[] destination, int Length, string debugLabel = "", long debugStartIndex = 0)
        {
            if (App.Settings.DisableStrokesAlgorithm)
            {
                AssignStrokesPlaceholder(k0, destination, Length, debugLabel, debugStartIndex);
            }
            else
            {
                AssignStrokesAlgorithm(k0, destination, Length, debugLabel, debugStartIndex);
            }
        }
    }
}
