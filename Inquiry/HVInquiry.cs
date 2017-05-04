using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Karst
{
    public class HVInquiry : Inquirer
    {
        public CycledArray<int> H;
        public CycledArray<int> V;
        public CycledArray<int> H2;

        public CycledArray<int> Hl
        {
            get { return (HSkipIndex == "L") ? H : H2; }
        }
        public CycledArray<int> Hr
        {
            get { return (HSkipIndex == "R") ? H : H2; }
        }

        public double Hl_last
        {
            get { return (double)Hl[Index - 1] / 1000; }
        }
        public double Hr_last
        {
            get { return (double)Hr[Index - 1] / 1000; }
        }
        public double Vl_last
        {
            get { return (double)Vl(Index - 1) / 100; }
        }
        public double Vr_last
        {
            get { return (double)Vr(Index - 1) / 100; }
        }

        /// <summary>
        /// Вернхяя точка ствола (в мм, точнее - в единицах значений, получаемых с контроллера)
        /// </summary>
        public int H0 { get; set; }
        /// <summary>
        /// Нижняя точка ствола (в мм, точнее - в единицах значений, получаемых с контроллера)
        /// </summary>
        public int HL { get; set; }
        /// <summary>
        /// Индекс положения скипа, приходящего с контроллера (L / R)
        /// </summary>
        public string HSkipIndex { get; set; }

        /// <summary>
        /// Объект для управления устройством
        /// </summary>
        private HVDevice Device;

        public override event EventHandler<DataRecievedEventArgs> DataReceived;

        /// <summary>
        /// Задержка перед выполнением следующего цикла чтения данных (мс)
        /// </summary>
        public const int PauseBetweenPosts = 10;

        /// <summary>
        /// Время последнего чтения Hsk
        /// </summary>
        public TimeSpan LastHskReadTime;
        /// <summary>
        /// Время последнего чтения Vsk
        /// </summary>
        public TimeSpan LastVskReadTime;

        public HVInquiry(HVDevice device)
        {
            H = new CycledArray<int>(Length);
            V = new CycledArray<int>(Length);
            H2 = new CycledArray<int>(Length);
            Device = device;
            Status = InquirerStatus.Initialization;
        }

        /// <summary>
        /// Возвращает положение второго скипа по положению первого, исходя из длины ствола
        /// </summary>
        /// <param name="Hsk"></param>
        /// <returns></returns>
        public int OtherH(int Hsk)
        {
            return H0 + HL - Hsk;
        }

        /// <summary>
        /// Скорость левого скипа в заданной точке
        /// </summary>
        /// <param name="i"></param>
        /// <returns></returns>
        public int Vl(long i)
        {
            return (HSkipIndex == "L") ? V[i] : -V[i];
        }
        /// <summary>
        /// Скорость правого скипа в заданной точке
        /// </summary>
        /// <param name="i"></param>
        /// <returns></returns>
        public int Vr(long i)
        {
            return (HSkipIndex == "L") ? -V[i] : +V[i];
        }

        public override void Start()
        {
            bool init = Device.InitCommPort();
            //this.StartTime = DateTime.Now;
            WaitForStart();
            TimeElapsed teHread = new TimeElapsed(), teVread = new TimeElapsed();
            DateTime dtHskRead = default(DateTime), dtVskRead;

            try
            {
                while (DoInquiry)   // пока поток не останавливают, продолжать опрос
                {
                    CheckTimeChange();

                    // получить текущие Hsk, Vsk
                    int Hsk, Vsk;
                    bool ok;
                    if (Device.CanReadHVSimultaneous)
                    {
                        teHread.Elapsed();
                        InquirerStatus oldStatus = Status;
                        // чтение
                        ok = Device.ReadHV(out Hsk, out Vsk);
                        // чтение прошло неудачно - повторить
                        if (ok)
                        {
                            Status = InquirerStatus.Ok;
                            // фиксируем время
                            LastHskReadTime = LastVskReadTime = teHread.Elapsed();
                            dtHskRead = dtVskRead = DateTime.Now.AddTicks(- Device.Modbus.WaitForAnswer.Ticks / 2);
                            // логирование
                            if (oldStatus != InquirerStatus.Ok)
                                App.Logger.Log(this.Name, "Связь установлена");
                        }
                        else
                        {
                            // если не можем прочитать более 0.3 сек - нет соединения
                            if ((DateTime.Now - dtHskRead).TotalSeconds > 0.3)
                            {
                                Status = InquirerStatus.NoConnection;
                                // логирование
                                if ((oldStatus == InquirerStatus.Ok) || (oldStatus == InquirerStatus.Initialization))
                                    App.Logger.Log(this.Name, "Ошибка чтения положения и скорости");
                            }
                            else
                            {
                                // не заполняем нулями массивы в течение таймаута, а пробуем прочитать еще 
                                Thread.Sleep(PauseBetweenPosts);
                                continue;
                            }
                        }
                    }
                    else
                    {
                        // чтение Hsk
                        teHread.Elapsed();
                        ok = Device.ReadHsk(out Hsk);
                        LastHskReadTime = teHread.Elapsed(); dtHskRead = DateTime.Now;
                        // чтение Vsk
                        teVread.Elapsed();
                        Device.ReadVsk(out Vsk);
                        LastVskReadTime = teVread.Elapsed(); dtVskRead = DateTime.Now;
                    }
                    // запись полученных значений в массив
                    DateTime dtI = (ok) ? dtHskRead : DateTime.Now;
                    long newIndex = GetActualIndex(dtI) + 1;
                    // заполнение массивов новыми данными по линейному закону
                    int oldHsk = 0, oldVsk = 0;
                    if (newIndex - Index > 0)
                    {
                        oldHsk = H[Index - 1];
                        oldVsk = V[Index - 1];
                        for (long i = Index; i < newIndex; i++)
                        {
                            H[i] = (int)((double)(Hsk - oldHsk) / (newIndex - Index) * (i - Index + 1) + oldHsk);
                            V[i] = (int)((double)(Vsk - oldVsk) / (newIndex - Index) * (i - Index + 1) + oldVsk);
                            if (ok)
                                H2[i] = H0 + HL - H[i];
                            else H2[i] = 0;
                        }
                    }
                    else
                    {
                        H[newIndex] = Hsk;
                        V[newIndex] = Vsk;
                        H2[newIndex] = H0 + HL - Hsk;
                    }
                    // массивы заполнены, обновляем индекс
                    DataRecievedEventArgs drea = new DataRecievedEventArgs(Index, newIndex - Index);
                    Index = newIndex;

                    // появились новые данные
                    if (DataReceived != null) DataReceived(this, drea);

                    // TODO: пауза между посылками к РПУ сейчас не менее 10 мс - может убрать Thread.Sleep?
                    Thread.Sleep(PauseBetweenPosts);
                }
            }
            catch (ThreadAbortException)
            {
            }
            catch (SystemException exc)
            {
                if (!(exc is TaskCanceledException))
                {
                    string msg = App.Logger.LogError(this.Name + ": ОШИБКА В ПОТОКЕ! Необходимо перезапустить программу.", exc);
                    MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception exc)
            {
                string msg = App.Logger.LogError(this.Name + ": СЕРЬЕЗНАЯ ОШИБКА В ПОТОКЕ! Необходимо перезапустить программу.", exc);
                MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (Device != null)
                {
                    Device.ClosePort();
                }
            }
        }

    }
}
