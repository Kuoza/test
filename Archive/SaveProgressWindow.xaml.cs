using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.IO;
using System.Runtime.InteropServices;

namespace Karst
{
    /// <summary>
    /// Interaction logic for SaveProgressWindow.xaml
    /// </summary>
    public partial class SaveProgressWindow : Window
    {
        /// <summary>
        /// Очередь, в кот. помещаются полные имена файла для копирования на флэш
        /// </summary>
        private ConcurrentQueue<string> CopyQueue = new ConcurrentQueue<string>();

        /// <summary>
        /// Поток копирования файлов, работает постоянно
        /// </summary>
        private Thread CopyThread;
        /// <summary>
        /// Разрешает работу потока и служит для его остановки
        /// </summary>
        private bool DoWork = true;

        /// <summary>
        /// Размер буфера, 1 Мб
        /// </summary>
        private int fileBufSize = 1024 * 1024;
        private byte[] fileBuf;

        /// <summary>
        /// Короткое имя копируемого файла
        /// </summary>
        private string ProcessingFile = "";
        /// <summary>
        /// Прогресс копирования файла, от 0 до 1
        /// </summary>
        private double ProcessingProgress = 0;
        public enum ProcessStatus { Processing, Success, Failed, Cancel };
        private ProcessStatus ProcessingStatus = ProcessStatus.Success;
        private DateTime SuccessTime;

        /// <summary>
        /// Последнее ошибочное сообщение (exception), возникшее при копировании файла
        /// </summary>
        public string ErrorMessage = "";

        public SaveProgressWindow()
        {
            InitializeComponent();

            CopyThread = new Thread(new ThreadStart(CopyProcess));
            CopyThread.Start();
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetDiskFreeSpaceEx(string lpDirectoryName, out ulong lpFreeBytesAvailable, out ulong lpTotalNumberOfBytes, out ulong lpTotalNumberOfFreeBytes);

        /// <summary>
        /// Копирует указанный файл на флэш
        /// </summary>
        public void CopyWindow(string FileName)
        {
            CopyQueue.Enqueue(FileName);
        }

        /// <summary>
        /// Поставить в очередь копирование дневного файла
        /// </summary>
        /// <param name="Date"></param>
        public void CopyDayFile(DateTime Date)
        {
            // добавить копирование файла в очередь
            string FileName = App.Archive.GetFileNameByTime(Date);
            CopyQueue.Enqueue(FileName);
        }

        /// <summary>
        /// Копирует БД (.mdf и .ldf)
        /// </summary>
        [Obsolete]
        public void CopyDatabaseMdf()
        {
            bool CopyOk = false;
            int OfflineRetries = 3;
            do
            {
                using (DB.KarstContext db = new DB.KarstContext())
                {
                    db.Database.ExecuteSqlCommand(System.Data.Entity.TransactionalBehavior.DoNotEnsureTransaction,
                        @"ALTER DATABASE ""Karst.DB.KarstContext"" SET OFFLINE WITH ROLLBACK IMMEDIATE   " +
                        @"ALTER DATABASE ""Karst.DB.KarstContext"" SET ONLINE ");
                }
                int CopyRetries = 3;
                do
                {
                    try
                    {
                        Thread.Sleep(200);
                        System.IO.File.Copy(@"D:\KarstData\Karst.DB.KarstContext.mdf", @"D:\KarstData\Karst.DB.KarstContext.(copy).mdf", true);
                        System.IO.File.Copy(@"D:\KarstData\Karst.DB.KarstContext_log.ldf", @"D:\KarstData\Karst.DB.KarstContext_log.(copy).ldf", true);
                        CopyOk = true;  // копирование успешно выполнено
                    }
                    catch (IOException)
                    {
                        CopyRetries--;
                    }
                } while ((CopyRetries > 0) && !CopyOk);

                OfflineRetries--;
            } while ((OfflineRetries > 0) && !CopyOk);
        }

        /// <summary>
        /// Создает backup-файл БД и ставит его в очередь на копирование
        /// </summary>
        public void CopyDatabase()
        {
            string BakName = App.Archive.DataPath + @"\Karst.DB." + DateTime.Now.ToString("yy-MM-dd") + ".bak";
            try
            {
                using (DB.KarstContext db = new DB.KarstContext())
                {
                    db.Database.ExecuteSqlCommand(System.Data.Entity.TransactionalBehavior.DoNotEnsureTransaction,
                        //@"BACKUP DATABASE ""Karst.DB.KarstContext"" TO DISK = '" + BakName + "'");
                    @"BACKUP DATABASE ["+ DB.KarstContext.DbName + @"] TO DISK = '" + BakName + "'");   //v1.0.0.14
                }
                CopyQueue.Enqueue(BakName);
            }
            catch
            {
                MessageBox.Show("Отсутствует или повреждена база данных "+ DB.KarstContext.DbName + " в "+ App.Archive.DataPath);  //v1.0.0.12
            }

        }

        /// <summary>
        /// Скопировать весь архив (включая БД)
        /// </summary>
        public void CopyAllDays()
        {
            // скопировать БД
            CopyDatabase();
            // определить список существующих файлов и поставить их в очередь
            DateTime Date = DateTime.Now.Date;
            for (int i = 0; i < 30; i++)
            {
                string FileName = App.Archive.GetFileNameByTime(Date);
                if (File.Exists(FileName)) CopyQueue.Enqueue(FileName);
                Date = Date.AddDays(-1);
            }
        }

        /// <summary>
        /// Скопировать лог-файл за один месяц, указываемый датой
        /// </summary>
        /// <param name="dateTime"></param>
        public void CopyLogFile(DateTime Date)
        {
            //int month = Date.Month;
            LogMessage log = new LogMessage();
            log.Time = Date;
            string FileName = App.Logger.GetMessageFileName(log);
            CopyQueue.Enqueue(FileName);
        }

        /// <summary>
        /// Очистить очередь
        /// </summary>
        public void ClearQueue()
        {
            string s;
            while (CopyQueue.TryDequeue(out s)) ;            
        }

        /// <summary>
        /// Основной метод потока, анализирующего очередь и копирующего файлы на флэш
        /// </summary>
        public void CopyProcess()
        {            
            while (DoWork)
            {
                string fileName, writeFileName;
                string copyPath = App.Archive.CopyPath;

                if (CopyQueue.TryDequeue(out fileName))
                {
                    // ицициализация имени очередного обрабатываемого файла и прогресса
                    ProcessingFile = fileName.Substring(fileName.LastIndexOf('\\') + 1);
                    ProcessingProgress = 0;

                    // в начале обработки очереди определить путь флэш-диска для копирования
                    if (ProcessingStatus != ProcessStatus.Processing)
                    {
                        copyPath = App.Archive.CopyPath; 
                    }

                    ProcessingStatus = ProcessStatus.Processing;

                    // обновить окно
                    SafetyInvoke(this.Show);
                    SafetyInvoke(this.UpdateProgress);
                    
                    // копировать файл, обновлять progress
                    FileStream readStream = null, writeStream = null;
                    try
                    {
                        if (!this.Dispatcher.HasShutdownStarted) this.Dispatcher.InvokeAsync(new Action(UpdateProgress));
                        // создать директорий на флэшке

                        DriveInfo[] drives;
                        DriveInfo drive;
                        drives = DriveInfo.GetDrives();
                        if (copyPath.StartsWith("auto", StringComparison.CurrentCultureIgnoreCase))
                        {
                            // если в натсройках указан выбор диска автоматически, находим последний извлекаемый диск
                            // условие срабатывает каждый раз при запуске новой очереди копирования
                            try
                            {
                                drive = drives.Last(d => d.DriveType == DriveType.Removable);
                                copyPath = drive.Name[0] + copyPath.Substring(4);
                            }
                            catch (InvalidOperationException)
                            {
                                throw new IOException("Не обнаружено USB-флэш диска для записи");
                            }
                        }
                        else
                        {
                            try
                            {
                                drive = drives.First(d => d.Name[0] == copyPath[0]);
                            }
                            catch (InvalidOperationException)
                            {
                                throw new IOException("Не обнаружен диск " + copyPath[0] + ":. Вставьте USB-флэшку");
                            }
                        }
                        if (!drive.IsReady)
                            throw new IOException("Диск " + copyPath[0] + " не готов для операций чтения/записи");

                        Directory.CreateDirectory(copyPath);
                        
                        // открыть файл для чтения
                        readStream = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, fileBufSize);                        
                        if (fileBuf == null) fileBuf = new byte[fileBufSize];

                        // проверим, хватает ли места
                        //ulong freeSpace, f2, f3;
                        //if (!GetDiskFreeSpaceEx(сopyPath, out freeSpace, out f2, out f3))
                        //    throw new IOException("Ошибка при оценке свободного места. Код " + Marshal.GetLastWin32Error());
                        if (drive.AvailableFreeSpace < readStream.Length)
                            throw new IOException("Недостаточно свободного места на флэш-диске.");

                        // открыть файл для записи
                        writeFileName = copyPath + @"\" + ProcessingFile;
                        writeStream = new FileStream(writeFileName, FileMode.Create, FileAccess.Write, FileShare.Write, fileBufSize);

                        // чтение-запись, обновление формы
                        int read = 0;
                        do
                        {
                            // проверка на отмену операции копирования
                            if (ProcessingStatus == ProcessStatus.Cancel)
                            {
                                writeStream.Close();
                                File.Delete(writeFileName);
                                break;      // прервать цикл копирования
                            }

                            read = readStream.Read(fileBuf, 0, fileBufSize);
                            if (read > 0)
                            {
                                writeStream.Write(fileBuf, 0, read);
                                writeStream.Flush();    // почему-то без Flush запись на флэшку происходит мгновенно
                            }

                            // обновить форму
                            ProcessingProgress = ((double)readStream.Position / readStream.Length);
                            SafetyInvoke(this.UpdateProgress);

                            //// задержка для проверки
                            //Thread.Sleep(10);
                        } while (read == fileBufSize);
                    }
                    catch (IOException exc)
                    {
                        // ошибочное сообщение при ошибке записи на флэш
                        ErrorWhenCopy(exc);
                    }
                    catch(UnauthorizedAccessException exc)
                    {
                        ErrorWhenCopy(exc);
                    }
                    finally
                    {
                        if (readStream != null) readStream.Close();
                        if (writeStream != null) writeStream.Close();

                        // удаление .vtn-файла и .bak-файла в отдельной try, чтобы цикл никогда не сломался
                        try
                        {
                            if (fileName.EndsWith(".vtn") && File.Exists(fileName)) File.Delete(fileName);
                            if (fileName.EndsWith(".bak") && File.Exists(fileName)) File.Delete(fileName);
                        }
                        catch (SystemException) { }
                    }
                    
                }
                else
                {   // Очередь пуста, ожидание
                    
                    if (ProcessingStatus == ProcessStatus.Processing)
                    {
                        ProcessingStatus = ProcessStatus.Success;
                        SuccessTime = DateTime.Now;
                        SafetyInvoke(this.UpdateProgress);
                        Thread.Sleep(5000);
                        // очередь пуста - закрыть окно
                        SafetyInvoke(this.Hide);
                    }

                    //// если процесс завершен успешно, закрыть окно с задержкой 5 сек.
                    //if ((ProcessingStatus == ProcessStatus.Success) && (this.IsVisible) && (DateTime.Now > SuccessTime.AddSeconds(5)))
                    //{
                    //    // очередь пуста - закрыть окно
                    //    SafetyInvoke(this.Hide);
                    //}
                    // при отмене - убрать окно
                    if ((ProcessingStatus == ProcessStatus.Cancel) && (this.IsVisible))
                    {
                        SafetyInvoke(this.UpdateProgress);
                        Thread.Sleep(2000);
                        SafetyInvoke(this.Hide);
                    }

                    Thread.Sleep(100);
                }
            }
        }

        /// <summary>
        /// Действия при ошибке копирования
        /// </summary>
        /// <param name="exc"></param>
        private void ErrorWhenCopy(Exception exc)
        {
            ProcessingStatus = ProcessStatus.Failed;
            ErrorMessage = exc.Message;
            ClearQueue();                           // очистить очередь

            SafetyInvoke(UpdateProgress);
        }

        /// <summary>
        /// Метод обновления статусов коирования для вывода пользователю
        /// </summary>
        private void UpdateProgress()
        {
            // прогресс копирования
            pbWriting.Value = ProcessingProgress;
            txtFileName.Text = ProcessingFile;

            imOk.Visibility = imCancel.Visibility = Visibility.Hidden;
            txtError.Text = "";

            // длина очереди
            int len = CopyQueue.Count;
            if (len > 0)
            {
                txtStatus.Text = "ещё " + len + " файл";
                if ((len >= 5) && (len <= 20)) txtStatus.Text += "ов";
                else
                {
                    len = len % 10;
                    if ((len >= 2) && (len <= 4)) txtStatus.Text += "а";
                    else if (len != 1) txtStatus.Text += "ов";
                }
            }
            else 
            {
                // очередь закончилась
                txtStatus.Text = "";
                if (ProcessingStatus == ProcessStatus.Success)
                {
                    txtFileName.Text = "Данные успешно скопированы на флэш";
                    imOk.Visibility = Visibility.Visible;
                }
            }

            // при отмене
            if (ProcessingStatus == ProcessStatus.Cancel)
            {
                imCancel.Visibility = Visibility.Visible;
                txtError.Text = "Копирование отменено пользователем";
            }
            // при ошибке копирования
            if (ProcessingStatus == ProcessStatus.Failed)
            {
                imCancel.Visibility = Visibility.Visible;
                txtError.Text = ErrorMessage;
            }
        }

        private void SafetyInvoke(Action a)
        {
            if (!this.Dispatcher.HasShutdownStarted) this.Dispatcher.InvokeAsync(a);
            
        }

        private void Window_Unloaded(object sender, RoutedEventArgs e)
        {
            // остановить поток
            DoWork = false;
        }

        /// <summary>
        /// Остановка работы
        /// </summary>
        internal void Stop()
        {
            DoWork = false;
        }

        /// <summary>
        /// Отмена копирования
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            // очистить очередь
            ClearQueue();
            // остановить копирование файла
            if (ProcessingStatus == ProcessStatus.Failed)
                this.Hide();
            else
                ProcessingStatus = ProcessStatus.Cancel;
        }

        /// <summary>
        /// При показе окна располагаем его в нужном месте
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Window_Activated(object sender, EventArgs e)
        {
            double right = this.Owner.Left + Owner.Width;
            double bottom = this.Owner.Top + Owner.Height;

            this.Left = right - this.Width - 50;
            this.Top = bottom - this.Height - 120;
        }

    }
}
