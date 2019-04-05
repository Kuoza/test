using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Karst
{
    public class DioInquiry : Inquirer
    {
        /// <summary>
        /// Объект для управления устройством
        /// </summary>
        private DioDevice Device;

        public override event EventHandler<DataRecievedEventArgs> DataReceived;

        /// <summary>
        /// Задержка перед выполнением следующего цикла чтения данных (мс)
        /// </summary>
        public int PauseBetweenPosts = 100;

        public DioInquiry(DioDevice device)
        {
            this.Device = device;
        }

        public override void Start()
        {
            bool init = Device.InitCommPort();
            //this.StartTime = DateTime.Now;
            WaitForStart();
            if (!init)
            {
                MessageBox.Show("DIO: Не могу открыть порт " + this.Device.ComPortNumber + " для обмена с IPC CON. ", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                while (DoInquiry)   // пока поток не останавливают, продолжать опрос
                {
                    if (Device.ReadState())
                    {
                        // got new data from DIO device

                        // TODO: rewrite calibrate
                        App.SSI_Processor.Calibrate(Device);

                        if (this.DataReceived != null) DataReceived(this, new DataRecievedEventArgs(0, 1));
                    }
                    else
                    {
                        // TODO: check if no connection for a long time
                    }

                    // 

                    // pause 100 ms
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
