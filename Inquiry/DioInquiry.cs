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

        /// <summary>
        /// New data received event 
        /// </summary>
        public override event EventHandler<DataRecievedEventArgs> DataReceived;

        /// <summary>
        /// Triggers on switching to Revision mode (after delay of ModeChangingDelay)
        /// </summary>
        public event EventHandler OnRevisionMode;
        /// <summary>
        /// Triggers on switching From Revision mode (after delay of ModeChangingDelay)
        /// </summary>
        public event EventHandler OnRevisionModeEnd;

        /// <summary>
        /// Timer delay to be sure the Revision Mode is switched on
        /// </summary>
        public TimeSpan ModeChangingDelay = new TimeSpan(0, 0, 2);      // 2 seconds

        /// <summary>
        /// The time from Revision Mode is swithed On
        /// </summary>
        public TOnOff ModeRevisionTon;
        /// <summary>
        /// The time from Revision Mode is swithed Off
        /// </summary>
        public TOnOff ModeRevisionToff;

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
            Device.ClosePort();  //1.0.0.9

            bool init = Device.InitCommPort();

            //this.StartTime = DateTime.Now;
            WaitForStart();
            if (!init)
            {
                App.Logger.Log("ошибка","DIO: Не могу открыть порт " + this.Device.ComPortNumber + " для обмена с IPC CON. "); //1.0.0.9
                /*if (App.DemoMode)
                    System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath, " -DEMO"); // to start new instance of application
                else
                    System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath); // to start new instance of application*/ //v1.0.0.28
                System.Diagnostics.Process.GetCurrentProcess().Kill();
                //MessageBox.Show("DIO: Не могу открыть порт " + this.Device.ComPortNumber + " для обмена с IPC CON. ", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);1.0.0.9
                //return;
            }

            this.ModeRevisionTon = new TOnOff(this.ModeChangingDelay);
            this.ModeRevisionToff = new TOnOff(this.ModeChangingDelay, TriggerMode.Off);
            this.ModeRevisionToff.DelayElapsedCount = 2;        // do not trigger for the first time

            try
            {
                // update IPC CON state on startup - set the same false state to `forbidden` relay
                Device.SetStartForbState(Device.ForbiddenState);

                while (DoInquiry)   // пока поток не останавливают, продолжать опрос
                {
                    if (Device.ReadState())
                    {
                        // got new data from DIO device

                        // TODO: rewrite calibrate
                        App.SSI_Processor.Calibrate(Device);

                        if (this.DataReceived != null) DataReceived(this, new DataRecievedEventArgs(0, 1));

                        // triggers only once after delay
                        if (ModeRevisionTon.IsOn(Device.ModeRevision))
                        {
                            if (this.OnRevisionMode != null) OnRevisionMode(this, EventArgs.Empty);
                        }
                        if (ModeRevisionToff.IsOn(Device.ModeRevision))
                        {
                            if (this.OnRevisionModeEnd != null) OnRevisionModeEnd(this, EventArgs.Empty);
                        }

                        this.Status = InquirerStatus.Ok;
                    }
                    else
                    {
                        // TODO: check if no connection for a long time
                        this.Status = InquirerStatus.NoConnection;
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
                    string msg = App.Logger.LogError(this.Name + ": ОШИБКА В ПОТОКЕ! Программа будет завершена.", exc);
                    /*Thread.Sleep(10000); //v1.0.0.13 //MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    if (App.DemoMode)
                        System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath, " -DEMO"); // to start new instance of application
                    else
                        System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath); // to start new instance of application*/ //v1.0.0.28
                    System.Diagnostics.Process.GetCurrentProcess().Kill();
                }
            }
            catch (Exception exc)
            {
                string msg = App.Logger.LogError(this.Name + ": СЕРЬЕЗНАЯ ОШИБКА В ПОТОКЕ! Программа будет завершена.", exc);
                /*Thread.Sleep(10000); //v1.0.0.13 //MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                if (App.DemoMode)
                    System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath, " -DEMO"); // to start new instance of application
                else
                    System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath); // to start new instance of application*/ //v1.0.0.28
                System.Diagnostics.Process.GetCurrentProcess().Kill();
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
