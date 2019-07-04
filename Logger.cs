using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Karst
{
    public class Logger : IDisposable
    {
        /// <summary>
        /// Путь для хранения файлов
        /// </summary>
        public string LogsPath = @"D:\KarstData";

        private StreamWriter File;
        private string CurFileName;

        /// <summary>
        /// Набор строк для записи в Log-файл
        /// </summary>
        private ConcurrentQueue<LogMessage> MsgsToLog = new ConcurrentQueue<LogMessage>();

        /// <summary>
        /// Разрешающее событие для выполнения логирования (сигнализирует о наличии новых данных для логирования)
        /// </summary>
        private AutoResetEvent logNeededEvent = new AutoResetEvent(false);

        /// <summary>
        /// Работатиль ли потоку логирования
        /// </summary>
        protected volatile bool DoLogging = true;

        public Logger()
        {
        }

        public Logger(string LogFilesPath) 
        {
            this.LogsPath = LogFilesPath;
        }

        //public async Task Log(string Event)
        //{
        //    if (File == null)
        //    {
        //        string FileName = "Log-1.txt";
        //        File = new StreamWriter(LogsPath + @"\" + FileName);
        //    }

        //    Thread.Sleep(5000);

        //    await File.WriteLineAsync(Event);
            
        //}

        /// <summary>
        /// Поставить сообщение для лога в очередь
        /// </summary>
        /// <param name="Event"></param>
        public void Log(string Event)
        {
            Log("", Event, LogMessageType.Regular);
        }

        public void Log(string Source, string Event)
        {
            Log(Source, Event, LogMessageType.Regular);
        }

        public string LogError(string ErrName, Exception exc)
        {
            string msg = String.Format(
                "{0}\r\n{1}: {2}\r\n{3}\r\n",
                ErrName, exc.GetType().ToString(), exc.Message, 
                "InnerMessage: " + ((exc.InnerException != null) ? exc.InnerException.Message : "null")
                );
            string msgWithStack = "\r\n" + msg + exc.StackTrace + "\r\n";

            Log("!ERROR!", msgWithStack, LogMessageType.Error);
            return msg;
        }

        public void Log(string Source, string Event, LogMessageType Type)
        {
            if ((Type == LogMessageType.Regular) || (Type == LogMessageType.Synchronizing) || (Type == LogMessageType.Error))
            {
                LogMessage msg = new LogMessage() { Time = DateTime.Now, Source = Source, Event = Event, Type = Type };
                Log(msg);
            }
        }

        public void Log(LogMessage msg)
        {
            MsgsToLog.Enqueue(msg);
            logNeededEvent.Set();
        }

        /// <summary>
        /// Поток, ожидающий поступление сигналов для логирования сообщений, выстроенных в очередь
        /// </summary>
        public void DoLog()
        {
            try
            {
                while (DoLogging)
                {
                    logNeededEvent.WaitOne();
                    LogMessage msg;
                    while (MsgsToLog.TryDequeue(out msg))
                    {
                        string newFileName = GetMessageFileName(msg);
                        if ((newFileName != CurFileName) || (File == null))
                        {
                            // закрыть прошлый файл, открыть новый
                            if (File != null) File.Close();
                            File = new StreamWriter(newFileName, true);
                            File.AutoFlush = true;
                            CurFileName = newFileName;
                        }
                        // записать в файл
                        File.WriteLine("{0}: {1,12}: {2}", msg.Time, msg.Source, msg.Event);
                    }
                }
            }
            catch (IOException)
            { }
            finally
            {
                if (File != null) File.Close();
            }
        }

        public string GetMessageFileName(LogMessage msg)
        {
            return LogsPath + @"\Log-" + msg.Time.ToString("yyyy-MM-dd") + ".txt";
        }

        /// <summary>
        /// Останавливает работу потока
        /// </summary>
        public void Stop()
        {
            DoLogging = false;
            logNeededEvent.Set();
        }

        public void Dispose()
        {
            File.Close();            
        }

        public string LogHVStr(AccelInquiry inq)
        {
            double H, V;
            if (inq == App.AccelInquiryL)
            {
                // левый сосуд
                H = App.HVInquiry.Hl_last;
                V = App.HVInquiry.Vl_last;
            }
            else
            {
                H = App.HVInquiry.Hr_last;
                V = App.HVInquiry.Vr_last;
            }
            return "V = " + V.ToString("F2") + "   H = " + H.ToString("F2");
        }
    }

    public class LogMessage
    {
        public DateTime Time { get; set; }
        public string Source { get; set; }
        public string Event { get; set; }
        public LogMessageType Type { get; set; }
    }

    public enum LogMessageType { Regular, Synchronizing, Error, }
}
