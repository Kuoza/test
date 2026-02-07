using Karst.DB;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Karst
{
    public class WriterState
    {
        public Inquirer inq { get; set; }
        public long LastDBIndex = 0;
        public long ToIndex = 0;
        // направление постпуления данных (вперед или докачка назад)
        public bool Forward = true;
    }
    /// <summary>
    ///  Используется для вызова WriteOldData: состояние и параметры вызова
    /// </summary>
    public class WriteParams
    {
        public WriterState state { get; set; }
        public DataRecievedEventArgs e { get; set; }
    }

    public enum UpdateStokesOption { None, Left, Right, LeftRight, All };

    public class Archive
    {
        public static bool DetailedArchiveLogs = true;

        private long FromIndex = 0;

        private long LastDBIndexL, LastDBIndexR = 0;
        private long LastHlTopIndex = 0, LastHrTopIndex = 0;

        //private int[] Xl, Yl, Zl, Xr, Yr, Zr, H, V;
        private InquiredSignals SigSet;
        private InquiredSignals SigSetAlarms;

        /// <summary>
        /// Дискретность записей
        /// </summary>
        private TimeSpan dT;

        /// <summary>
        /// Разрешающее событие для выполнения архивирования (сигнализирует о наличии новых данных для архивирования)
        /// </summary>
        private AutoResetEvent archiveNeededEvent = new AutoResetEvent(false);

        private AutoResetEvent archiveExecutes = new AutoResetEvent(true);

        /// <summary>
        /// Вести ли опрос
        /// </summary>
        protected volatile bool DoInquiry = true;

        /// <summary>
        /// Время добавления alarm-записи в БД 
        /// </summary>
        public TimeSpan AddToDbTime;
        /// <summary>
        /// Событие: новый alarm добавлен
        /// </summary>
        public event EventHandler NewAlarmAdded;

        /// <summary>
        /// Stage Loads updated (new cycle processed)
        /// </summary>
        public event EventHandler StageLoadsUpdated;


        private double[] Stages;

        /// <summary>
        /// Пределы по осям в mG, превышение которых приводит к появлению аларма
        /// </summary>
        public int AccelHighAlarmLimit { get; set; }

        private WriterState LoldWriter = new WriterState() { inq = App.AccelInquiryL, Forward = false };
        private WriterState LactWriter = new WriterState() { inq = App.AccelInquiryL };
        private WriterState RoldWriter = new WriterState() { inq = App.AccelInquiryR, Forward = false };
        private WriterState RactWriter = new WriterState() { inq = App.AccelInquiryR };
        private WriterState HVWriter = new WriterState() { inq = App.HVInquiry };

        public Archive()
        {
            // подписка на событие обновления данных
            App.CombSigs.DataReceived += CombSigs_DataReceived;
            App.AccelInquiryL.OldDataReceived += AccelInquiryL_OldDataReceived;
            App.AccelInquiryL.DataReceived += AccelInquiryL_DataReceived;
            App.AccelInquiryR.OldDataReceived += AccelInquiryR_OldDataReceived;
            App.AccelInquiryR.DataReceived += AccelInquiryR_DataReceived;
            App.HVInquiry.DataReceived += HVInquiry_DataReceived;
            App.HVInquiry.HlCycleEnded += HVInquiry_HlCycleEnded;
            App.HVInquiry.HrCycleEnded += HVInquiry_HrCycleEnded;

            dT = new TimeSpan(App.CombSigs.Resolution * 10000);
            AccelHighAlarmLimit = 1000;
            this.Stages = HVInquiry.Stages;
        }

        // ----------- CYCLES ---------------------
        private void AddCycleToDb(Cycle cycle)
        {
            // вставка записи в БД  (создание контекста каждый раз практически Не увеличивает время вставки, ~25 мсек.) 
            try
            {
                TimeElapsed te = new TimeElapsed();
                using (DB.KarstContext db = new KarstContext())
                {
                    db.Cycles.Add(cycle);
                    db.SaveChanges();
                }
                //AddToDbTime = te.Elapsed();
            }
            catch (System.Data.Entity.Core.ProviderIncompatibleException exc)
            {
                string errmsg = App.Logger.LogError("AddCycleToDb ProviderIncompatibleException: Не удается найти MS SQL LocalDB.", exc);
                MessageBox.Show(errmsg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void AddBatteryToDb(Battery batt)   //v1.0.0.39
        {
            // вставка записи в БД  (создание контекста каждый раз практически Не увеличивает время вставки, ~25 мсек.) 
            try
            {
                using (DB.KarstContext db = new KarstContext())
                {
                    db.Batteries.Add(batt);
                    db.SaveChanges();
                }
            }
            catch (System.Data.Entity.Core.ProviderIncompatibleException exc)
            {
                string errmsg = App.Logger.LogError("AddBatteryToDb ProviderIncompatibleException: Не удается найти MS SQL LocalDB.", exc);
                MessageBox.Show(errmsg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public int? GetBeginCycleForDay(DateTime dt)
        {
            using (DB.KarstContext db = new KarstContext())
            {
                // fing datetime range
                DateTime dayStart = dt.Date.AddHours(App.Settings.DayBeginHour);
                DateTime dayEnd = dayStart.AddDays(1);
                /*
                if (dt < dayStart)
                {
                    dayEnd = dayStart;
                    dayStart = dayStart.AddDays(-1);
                }
                */

                var cycles = from m in db.Cycles
                             where m.Time > dayStart 
                             where m.Time < dayEnd     //v1.0.0.15
                             select m;

                int? nsk = cycles.Min(msg => (int?)msg.AbsNsk);
                return nsk;
                //return (nsk.HasValue)? nsk.Value : this.LastNsk;
            }
        }

        public int? GetEndCycleForDay(DateTime dt)
        {
            using (DB.KarstContext db = new KarstContext())
            {
                // fing datetime range
                DateTime dayStart = dt.Date.AddHours(App.Settings.DayBeginHour);
                DateTime dayEnd = dayStart.AddDays(1);
                /*
                if (dt < dayStart)
                {
                    dayEnd = dayStart;
                    dayStart = dayStart.AddDays(-1);
                }
                */

                var cycles = from m in db.Cycles
                             where m.Time > dayStart     //v1.0.0.15
                             where m.Time < dayEnd 
                             select m;

                int? nsk = cycles.Max(msg => (int?)msg.AbsNsk);
                return nsk;
                //return (nsk.HasValue) ? nsk.Value : 1;
            }
        }

        public DateTime GetNowCalendarDate()
        {
            return DateTime.Now.AddHours(-App.Settings.DayBeginHour).Date;
        }

        public class CyclesRange
        {
            public int StartCycle { get; set; }
            public int EndCycle { get; set; }
            public bool IsToday { get; set; }
        }

        private Dictionary<DateTime, int> StartCycleOfDay = new Dictionary<DateTime, int>();
        private Dictionary<DateTime, int> EndCycleOfDay = new Dictionary<DateTime, int>();

        public CyclesRange GetDateCycles(DateTime date)
        {
            // determine date selected in calendar (or set `today`)
            // cache startCycle for some day
            int startCycle;
            // use App.Archive.LastNsk for today
            int endCycle;

            DateTime nowDate = App.Archive.GetNowCalendarDate();
            bool today = false;
            if (date == nowDate)
            {
                today = true;
            }

            // determine Begin cycle number using cache
            if (StartCycleOfDay.ContainsKey(date) && StartCycleOfDay[date] > 1)
            {
                startCycle = StartCycleOfDay[date];
            }
            else
            {
                int? c = App.Archive.GetBeginCycleForDay(date);
                if (c.HasValue)
                {
                    // got value, cache
                    startCycle = StartCycleOfDay[date] = c.Value;
                }
                else
                {
                    // data from future, no cache
                    startCycle = App.Archive.LastNsk + 1;
                }
            }

            // determine End cycle number using cache
            // End cycle of today is always known = LastNsk
            if (!today)
            {
                if (EndCycleOfDay.ContainsKey(date) && EndCycleOfDay[date] > 1)
                {
                    endCycle = EndCycleOfDay[date];
                }
                else
                {
                    int? c = App.Archive.GetEndCycleForDay(date);
                    if (c.HasValue)
                    {
                        // got value, cache
                        endCycle = EndCycleOfDay[date] = c.Value;
                    }
                    else
                    {
                        // data from very start, no cache
                        endCycle = 1;
                    }
                }
            }
            else
            {
                endCycle = App.Archive.LastNsk;
            }

            return new CyclesRange
            {
                StartCycle = startCycle,
                EndCycle = endCycle,
                IsToday = today
            };
        }

        // ----------- END OF CYCLES ---------------------

        private void HVInquiry_HlCycleEnded(object sender, EventArgs e)
        {
            this.LastNsk = this.LastNsk + 1;

            // save event of skip arriving
            Cycle cycle = new Cycle
            {
                Time = DateTime.Now,
                AbsNsk = this.LastNsk,
                Hsk = App.HVInquiry.Hl_last,
                SkipName = "L"
            };
            this.AddCycleToDb(cycle);

            // Postpone and write loads if data is ready
            LastHlTopIndex = UpdateStrokesAndLoads(App.AccelInquiryL, LastHlTopIndex);
        }

        private void HVInquiry_HrCycleEnded(object sender, EventArgs e)
        {
            // save event of skip arriving
            Cycle cycle = new Cycle
            {
                Time = DateTime.Now,
                AbsNsk = this.LastNsk,
                Hsk = App.HVInquiry.Hr_last,
                SkipName = "R"
            };
            this.AddCycleToDb(cycle);

            // Postpone and write loads if data is ready
            LastHrTopIndex = UpdateStrokesAndLoads(App.AccelInquiryR, LastHrTopIndex);
        }

        /// <summary>
        /// Write loads if data is ready
        /// from LastHlTopIndex --- to current App.HVInquiry.Index;
        /// </summary>
        /// <param name="inquirer"></param>
        /// <param name="LastNsk"></param>
        /// <param name="lastCycleBeginIndex"></param>
        /// <param name="indexToWait"></param>
        /// <returns></returns>
        private long UpdateStrokesAndLoads(AccelInquiry inquirer, long LastHTopIndex)
        {
            // save current Hsk index to wait accel inquirer for data downloading till this index
            int LastNsk = this.LastNsk;
            long indexToWait = App.HVInquiry.Index;
            indexToWait = App.HVInquiry.GetActualIndex(App.HVInquiry.GetIndexTime(indexToWait).AddMilliseconds(App.Settings.WriteStageLoadsDelay / 2));
            long lastCycleBeginIndex = LastHTopIndex;

            // check if the winder in Revision mode?
            if (App.DioDevice.ModeRevision)
            {
                App.Logger.Log(inquirer.ShortName + " cycleEnded task in REVISION mode", String.Format("Skip processing. lastCycleBeginIndex={0}, indexToWait={1}, curIndex={2}, Nsk={3}, {4} - {5}", 
                    lastCycleBeginIndex, indexToWait, inquirer.Index, LastNsk,
                    App.HVInquiry.GetIndexTime(lastCycleBeginIndex),
                    App.HVInquiry.GetIndexTime(indexToWait)
                    ));
                return indexToWait;
            }

            // TODO: call it from WriteOldData or CheckAccelExceed instead of delay
            // Postpone and write loads if data is ready
            Task.Delay(App.Settings.WriteStageLoadsDelay).ContinueWith(t =>
            {
                // adjust range to process - after long delay of skip in one place
                int maxRange = 1000 / App.Settings.Resolution * 600; // 10 minutes
                if (indexToWait - lastCycleBeginIndex > maxRange)
                {
                    lastCycleBeginIndex = indexToWait - maxRange;
                }
                App.Logger.Log(inquirer.ShortName + " cycleEnded task", String.Format("lastCycleBeginIndex={0}, indexToWait={1}, curIndex={2}, Nsk={3}, {4} - {5}", 
                    lastCycleBeginIndex, indexToWait,inquirer.Index, LastNsk,
                    App.HVInquiry.GetIndexTime(lastCycleBeginIndex),
                    App.HVInquiry.GetIndexTime(indexToWait)
                    ));
                if (indexToWait > inquirer.Index)
                    App.Logger.Log(inquirer.ShortName + " Stokes LATE", String.Format("lastCycleBeginIndex={0}, indexToWait={1}, curIndex={2}", lastCycleBeginIndex, indexToWait, inquirer.Index));

                InquiredSignals sigSet = CalcAndSaveStrokes(inquirer.ShortName, indexToWait, lastCycleBeginIndex);

                AnalyzeAndSaveCycleLoads(indexToWait, lastCycleBeginIndex, LastNsk, inquirer, sigSet);
            });


            // continue analyzing from the index we've finished
            LastHTopIndex = indexToWait;
            return LastHTopIndex;
        }

        private void CheckForDataMissingAndLog(string skipName, int[] X, int[] Y, int[] Z, int Length, long absoluteIndex)
        {
            if (Length > X.Length)
            {
                App.Logger.Log("CheckForDataMissingAndLog " + skipName, String.Format(
                    "WRONG array length, X.length={0}, Length={1}", X.Length, Length));
                Length = X.Length;
            }
            bool ZerosSequence = false;
            int startIndex = 0;
            for (int i = 0; i < Length; i++)
            {
                bool missing = (X[i] == 0 && Y[i] == 0 && Z[i] == 0);
                bool lastEnds = false;
                if (missing)
                {
                    if (!ZerosSequence)
                    {
                        ZerosSequence = true;
                        startIndex = i;
                    }
                    else if (i == Length - 1)
                    {
                        lastEnds = true;
                    }
                }
                if ((!missing && ZerosSequence) || lastEnds)
                {
                    // sequence ends
                    ZerosSequence = false;
                    int count = i - startIndex;
                    if (count > 50)
                    {
                        // log zero sequence
                        AccelInquiry inquirer = (skipName == "L") ? App.AccelInquiryL : App.AccelInquiryR;
                        App.Logger.Log("CheckForDataMissingAndLog " + skipName, String.Format(
                            "ZEROS sequence found, startIndex={0}, count={1}, from={2}, to={3}", 
                            startIndex, count,
                            inquirer.GetIndexTime(absoluteIndex + startIndex),
                            inquirer.GetIndexTime(absoluteIndex + startIndex + count)
                            ));
                    }
                }
            }
        }

        private InquiredSignals CalcAndSaveStrokes(string skipName, long indexToWait, long lastCycleBeginIndex)
        {
            long count = indexToWait - lastCycleBeginIndex;
            //this.SigSetAlarms = this.PrepareSigSet(this.SigSetAlarms, count);
            this.SigSetAlarms = new InquiredSignals(count);
            App.CombSigs.FillArrays(lastCycleBeginIndex, count, SigSetAlarms);

            // TODO: DEBUG: analyze for zeros (no data) in source channels
            CheckForDataMissingAndLog("L", SigSetAlarms.Xl, SigSetAlarms.Yl, SigSetAlarms.Zl, (int)count, lastCycleBeginIndex);
            CheckForDataMissingAndLog("R", SigSetAlarms.Xr, SigSetAlarms.Yr, SigSetAlarms.Zr, (int)count, lastCycleBeginIndex);

            if (skipName == "L")
            {
                StrokesRecognizer.AssignStrokes(SigSetAlarms.Xl, SigSetAlarms.Xl2, (int)count, "XL", lastCycleBeginIndex);
                StrokesRecognizer.AssignStrokes(SigSetAlarms.Yl, SigSetAlarms.Yl2, (int)count, "YL", lastCycleBeginIndex);
                StrokesRecognizer.AssignStrokes(SigSetAlarms.Zl, SigSetAlarms.Zl2, (int)count, "ZL", lastCycleBeginIndex);
                SigSetAlarms.markMissingStrokes("L", count);
            }
            else
            {
                StrokesRecognizer.AssignStrokes(SigSetAlarms.Xr, SigSetAlarms.Xr2, (int)count, "XR", lastCycleBeginIndex);
                StrokesRecognizer.AssignStrokes(SigSetAlarms.Yr, SigSetAlarms.Yr2, (int)count, "YR", lastCycleBeginIndex);
                StrokesRecognizer.AssignStrokes(SigSetAlarms.Zr, SigSetAlarms.Zr2, (int)count, "ZR", lastCycleBeginIndex);
                SigSetAlarms.markMissingStrokes("R", count);
            }

            // TODO: put processed X', Y' signals in Inquierer and manage them as other signals (then no need to read-write on archiving)
            // DEBUG: Clone signals for writing
            InquiredSignals signalsToArchive = this.SigSetAlarms.Clone();

            archiveExecutes.WaitOne();
            try
            {
                UpdateStokesOption updateStokesOption = (skipName == "L") ? UpdateStokesOption.Left : UpdateStokesOption.Right;
                Write(lastCycleBeginIndex, count, signalsToArchive, updateStokesOption);
            }
            catch (SystemException exc)
            {
                if (!(exc is TaskCanceledException))
                {
                    string msg = App.Logger.LogError(
                        String.Format("Archive.CalcAndSaveStrokes: ОШИБКА АРХИВИРОВАНИЯ! iFrom={0}, Count={1}", lastCycleBeginIndex, count) + exc.StackTrace,
                        exc);
                    //MessageBox.Show(msg + exc.StackTrace, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                archiveExecutes.Set();
            }
            return SigSetAlarms;
        }

        private void AnalyzeAndSaveCycleLoads(long indexToWait, long lastCycleBeginIndex, int LastNsk, AccelInquiry inquirer, InquiredSignals sigSet)
        {
            long count = indexToWait - lastCycleBeginIndex;
            if (inquirer.Index >= indexToWait)
            {
                TimeElapsed te = new TimeElapsed();
                StageLoads[] stageLoadsPos = new StageLoads[HVInquiry.Stages.Length];
                StageLoads[] stageLoadsNeg = new StageLoads[HVInquiry.Stages.Length];
                for (int j = 0; j < HVInquiry.Stages.Length; j++)
                {
                    stageLoadsPos[j] = new StageLoads()
                    {
                        SkipName = (inquirer == App.AccelInquiryL) ? "L" : "R",
                        AbsNsk = LastNsk,
                        Direction = +1,
                        StageNum = j + HVInquiry.StageOffset,
                        X = 0, Y = 0, Z = 0  //1.0.0.23
                    };
                    stageLoadsNeg[j] = new StageLoads()
                    {
                        SkipName = (inquirer == App.AccelInquiryL) ? "L" : "R",
                        AbsNsk = (inquirer == App.AccelInquiryL) ? LastNsk : LastNsk - 1,       // right skip stores data for last skip
                        Direction = -1,
                        StageNum = j + HVInquiry.StageOffset,
                        X = 0, Y = 0, Z = 0  //1.0.0.23
                    };
                }
                //int lastStage = HVInquiry.StageOffset;    1.0.0.26

                //for (long i = lastCycleBeginIndex; i < indexToWait; i++)
                for (int i = 0; i < count; i++)
                {
                    // get Hsk
                    /*
                    double H = ((inquirer == App.AccelInquiryL)? App.HVInquiry.Hl[i] : App.HVInquiry.Hr[i]) / 1000;
                    double V = ((inquirer == App.AccelInquiryL) ? App.HVInquiry.Vl(i) : App.HVInquiry.Vr(i)) / 100;
                    */
                    double H = ((inquirer == App.AccelInquiryL) ? sigSet.H[i] : sigSet.H2[i]) / 1000;
                    double V = ((inquirer == App.AccelInquiryL) ? sigSet.V[i] : -sigSet.V[i]) / 100;        // TODO: check speed sign

                    // search from last index -1 for faster lookup
                    //int currentStage = HVInquiry.GetStageNum(H, lastStage - HVInquiry.StageOffset - 2);1.0.0.26
                    //if (currentStage != lastStage)1.0.0.26
                    //{1.0.0.26
                        // if stage changed, search again
                        int currentStage = HVInquiry.GetStageNum(H);
                    //}1.0.0.26
                    //lastStage = currentStage;1.0.0.26

                    // get stage
                    StageLoads stageLoad = (V > 0) ? stageLoadsPos[currentStage - HVInquiry.StageOffset] : stageLoadsNeg[currentStage - HVInquiry.StageOffset];
                    // do not count Max if speed = 0 
                    if (V == 0) continue;
                    // choose arrays depending on inquirer
                    int[] X = (inquirer == App.AccelInquiryL) ? sigSet.Xl2 : sigSet.Xr2;
                    int[] Y = (inquirer == App.AccelInquiryL) ? sigSet.Yl2 : sigSet.Yr2;
                    int[] Z = (inquirer == App.AccelInquiryL) ? sigSet.Zl2 : sigSet.Zr2;
                    bool isMissing = (inquirer == App.AccelInquiryL) ? sigSet.LDataMissing(i) : sigSet.RDataMissing(i);
                    // looking for a maximum by each axis
                    if (Math.Abs(X[i]) > stageLoad.X) stageLoad.X = (Math.Abs(X[i]));
                    if (Math.Abs(Y[i]) > stageLoad.Y) stageLoad.Y = (Math.Abs(Y[i]));
                    if (Math.Abs(Z[i]) > stageLoad.Z) stageLoad.Z = (Math.Abs(Z[i]));
                    if (isMissing) stageLoad.IsMissing = isMissing;

                    // save maximum speeed
                    if (Math.Abs(V) > Math.Abs(stageLoad.Vsk)) stageLoad.Vsk = V;
                }
                TimeSpan TimeToFillLoadsForCycle = te.Elapsed();

                // loop over stages to find maximum in case of several warning stages in a row (add IsAlarm property)
                SetSingleAlarmInStagesRow(stageLoadsNeg, (inquirer == App.AccelInquiryL) ? "L-1" : "R-1");
                SetSingleAlarmInStagesRow(stageLoadsPos, (inquirer == App.AccelInquiryL) ? "L+1" : "R+1");

                // Save loads in DB (bulk insert)
                using (DB.KarstContext db = new KarstContext())
                {
                    db.StageLoads.AddRange(stageLoadsNeg);
                    db.StageLoads.AddRange(stageLoadsPos);
                    db.SaveChanges();
                }
                TimeSpan TimeToInsertLoadsToDb = te.Elapsed();

                // raise event
                if (StageLoadsUpdated != null) StageLoadsUpdated(this, EventArgs.Empty);

                // analyze stokes to Forbid Start
                App.ForbidAnalyzer.ProcessCycle(LastNsk, (inquirer == App.AccelInquiryL) ? "L" : "R");
            }
        }

        /// <summary>
        /// loop over stages to find maximum in case of several warning stages in a row (add IsAlarm property)
        /// </summary>
        /// <param name="stageLoad"></param>
        private static void SetSingleAlarmInStagesRow(StageLoads[] stageLoad, string debugLabel = "")
        {
            int AxisLoad(int i, int j) { return (i == 0) ? stageLoad[j].X : stageLoad[j].Y; }  //1.0.0.27

            //for (int j = 0; j < HVInquiry.Stages.Length; j++)
            for (int i = 0; i < 2; i++)  //1.0.0.27 0=x 1=y
            {
                int j = 0;
                while (j < HVInquiry.Stages.Length) //1.0.0.26
                {
                    
                    // look for stages with warning loads - mark only one in row
                    //if ((stageLoad[j].X >= App.Settings.AccelWarningLevel) || (stageLoad[j].Y >= App.Settings.AccelWarningLevel))   //1.0.0.24 скобки
                    if (AxisLoad(i,j) >= App.Settings.AccelWarningLevel)  //1.0.0.27
                    {
                        // new set of warning stages in a row, find maximum
                        int startFrom = j;
                        int indexMax = j;
                        int indexMax2 = j;  //1.0.0.27
                        j++;
                        while ((j < HVInquiry.Stages.Length) && (AxisLoad(i,j) >= App.Settings.AccelWarningLevel))  //1.0.0.27
                            //((stageLoad[j].X >= App.Settings.AccelWarningLevel) || (stageLoad[j].Y >= App.Settings.AccelWarningLevel))) //1.0.0.24 скобки
                        {
                            //if ((stageLoad[j].X > stageLoad[indexMax].X) || (stageLoad[j].Y > stageLoad[indexMax].Y))   //1.0.0.24 скобки
                            if (AxisLoad(i,j) > AxisLoad(i,indexMax))  //1.0.0.27
                            {
                                indexMax = j;
                                indexMax2 = j;  //1.0.0.27
                            }
                            if (AxisLoad(i, j) == AxisLoad(i, indexMax))  //1.0.0.27 второй макс если площадка
                            {
                                indexMax2 = j;
                            }
                            j++;
                        }
                        indexMax = (indexMax + indexMax2) / 2;  //1.0.0.27
                                                                // mark stage with found maximum
                        stageLoad[indexMax].IsWarning = true;
                        App.ForbidAnalyzer.AddWarningStage(stageLoad[indexMax]);

                        // DEBUG logging
                        App.Logger.Log("SetSingleAlarmInStagesRow: " + debugLabel,
                            String.Format("from={0}, to={1}, max={2}, X={3}, Y={4}, Nsk={5}, Dir={6}, i={7}",
                                startFrom + HVInquiry.StageOffset,
                                j + HVInquiry.StageOffset,
                                indexMax + HVInquiry.StageOffset,
                                stageLoad[indexMax].X, stageLoad[indexMax].Y, stageLoad[indexMax].AbsNsk,
                                stageLoad[indexMax].Direction, i
                            ));

                        // Assign other stages to previous values.
                        int assignTo = (startFrom > 0) ? startFrom - 1 : j;
                        if (j == HVInquiry.Stages.Length) assignTo--;
                        for (int k = startFrom; k < j; k++)
                        {
                            if (k != indexMax)
                            {
                                if (i == 0)  //1.0.0.27
                                {
                                    stageLoad[k].X = stageLoad[assignTo].X;
                                }
                                else stageLoad[k].Y = stageLoad[assignTo].Y;
                            }
                        }
                    }
                    else j++;   //1.0.0.26
                }
            }
        }

        /// <summary>
        /// Остановить работу потока
        /// </summary>
        public void Stop()
        {
            DoInquiry = false;
            archiveNeededEvent.Set();
        }

        /// <summary>
        /// OBSOLETE: Основной метод потока
        /// </summary>
        public void DoArchive()
        {
            Directory.CreateDirectory(DataPath);

            // update cache of last Nsk by reading
            LastNsk = LastNsk;

            while (DoInquiry)
            {
                archiveNeededEvent.WaitOne();
                // в потоке архивирования принято событие: DataReceived
                // если во время архивации поступит два события, сигнал поступит только один

                WriteInArchive();
            }

            if (karFile != null) karFile.Close();
        }

        /// <summary>
        /// OBSOLETE: Запись последних поступивших данных в Архив, выполняется только одним основным потоком архивирования
        /// </summary>
        private void WriteInArchive()
        {
            // пока нет описаний сигналов - ждем загрузки
            if (UpdatableGraphView.SigsDescr == null) return;

            // последний известный индекс
            long ToIndex = App.CombSigs.effIndex;
            if (ToIndex == FromIndex) return;

            long length = ToIndex - FromIndex;

            if ((SigSet == null) || (SigSet.Length < length))
            {
                SigSet = new InquiredSignals(length);
            }

            // архивирование промежутка [FromIndex, ToIndex)
            // вначале вырезаем массивы
            App.CombSigs.FillArrays(FromIndex, length, SigSet);

            Write(FromIndex, length, SigSet);

            // если все хорошо, в следующий раз архивируем с нового индекса
            FromIndex = ToIndex;

            // ***** ЗАПИСЬ В БД
            // анализируем данные на превышение лимитов
            CheckAccelExceed(App.AccelInquiryL, ToIndex, ref LastDBIndexL);
            CheckAccelExceed(App.AccelInquiryR, ToIndex, ref LastDBIndexR);

        }

        /// <summary>
        /// делает запись в БД уровень заряда батарей
        /// </summary>
        DateTime TimeL, TimeR;
        private void WriteBattery(AccelInquiry inq)             //v1.0.0.39
        {
            TimeSpan dt;
            dt = DateTime.Now - TimeL;
            if (inq == App.AccelInquiryR) dt = DateTime.Now - TimeR;
            if (dt.TotalSeconds > 5)        //раз в пять секунд пишем
            {
                if (inq.BatteryPerc != 0)   //v1.0.0.41
                {
                    Battery batt = new Battery
                    {
                        Time = DateTime.Now,
                        BattPerc = inq.BatteryPerc,
                        SkipName = (inq == App.AccelInquiryL) ? "L" : "R"
                    };
                    this.AddBatteryToDb(batt);
                }
                if (inq == App.AccelInquiryL) TimeL = DateTime.Now;
                if (inq == App.AccelInquiryR) TimeR = DateTime.Now;
            }
        }

        // saves date time of last Alarm message in AlarmMessages table to exlude duplicates
        private DateTime LastAlarmDateTime = new DateTime();

        /// <summary>
        /// Проверят превышение ускорений по заданному скипу AccelInquiry, и если такое имеет место, делает запись в БД
        /// </summary>
        /// <param name="inq"></param>
        /// <param name="ToIndex"></param>
        /// <param name="LastDbIndex"></param>
        /// <param name="reverse">чисто Информативное поле для отладки. Реверс определяется в переменной r </param>
        private void CheckAccelExceed(AccelInquiry inq,  long ToIndex, ref long LastDbIndex, bool ignoreTime = false, bool reverse = false)
        {
            int indexes2sec = 2000 / (int)dT.TotalMilliseconds;

            int limitX, limitY, limitZ;
            int maxX = 0, maxY = 0, maxZ = 0;
            limitX = limitY = limitZ = AccelHighAlarmLimit;

            long exceedIndex = 0;
            int r = (ToIndex > LastDbIndex) ? 1 : -1;   // реверс для обратной закачки

            WriteBattery(inq);    //v1.0.0.40
            /*
            App.Logger.Log(inq.Name, String.Format(
                reverse + " CheckAccelExceed. ToIndex = {0}; LastDbIndex = {1}; ignoreTime = {2};",
                ToIndex, LastDbIndex, ignoreTime)
            );
            */

            for (long ir = r * LastDbIndex; ir < r * ToIndex; ir++)     // ir < 0, r=-1
            {
                long i = ir * r;                                        //  i > 0, r=-1
                bool exceed = false;        // факт превышения уставок 
                if (Math.Abs(inq.X[i]) > limitX) exceed = true;
                if (Math.Abs(inq.Y[i]) > limitY) exceed = true;
                if (Math.Abs(inq.Z[i]) > limitZ) exceed = true;

                if ((exceed) && (exceedIndex == 0))     // замечено превышение в первый раз
                {
                    exceedIndex = i;
                    // смотрим, хватает ли данных, чтобы найти максимум на участке 2 сек. Если нет - уходим, 
                    // продолжим с того же места
                    if (ir + indexes2sec >= r * ToIndex && !ignoreTime)
                    {
                        LastDbIndex = i;
                        return;
                    }
                }

                // поиск максимума по X, Y, Z в течение 2 сек.
                if (exceedIndex > 0)
                {
                    if (Math.Abs(inq.X[i]) > Math.Abs(maxX)) maxX = inq.X[i];
                    if (Math.Abs(inq.Y[i]) > Math.Abs(maxY)) maxY = inq.Y[i];
                    if (Math.Abs(inq.Z[i]) > Math.Abs(maxZ)) maxZ = inq.Z[i];
                }

                // прошли участок поиска максимума?
                if ((exceedIndex > 0) &&
                    // либо вышли из 2сек интервала, либо при игнорировании проанализировали последний индекс
                    ((ir - r * exceedIndex >= indexes2sec) || (ignoreTime && ir == r * ToIndex - 1)))
                {
                    // записываем в БД
                    AlarmMessage msg = new AlarmMessage()
                    {
                        X = maxX,
                        Y = maxY,
                        Z = maxZ,
                        Xalm = (Math.Abs(maxX) > limitX),
                        Yalm = (Math.Abs(maxY) > limitY),
                        Zalm = (Math.Abs(maxZ) > limitZ),
                        SkipName = (inq == App.AccelInquiryL) ? "L" : "R",
                        Time = inq.GetIndexTime(exceedIndex),
                        // разные Vsk в БД для разных скипов, отличаются знаком. Вверх +, вниз -
                        Vsk = (inq == App.AccelInquiryL) ? (double)App.HVInquiry.Vl(exceedIndex) / 100 : (double)App.HVInquiry.Vr(exceedIndex) / 100,
                        // разные Hsk в БД для разных скипов
                        Hsk = (inq == App.AccelInquiryL) ? App.HVInquiry.Hl[exceedIndex] : App.HVInquiry.Hr[exceedIndex],
                        AbsNsk = this.LastNsk,
                    };
                    msg.Hsk = (double)msg.Hsk / 1000;
                    
                    // check to not insert the same record twice
                    if (this.LastAlarmDateTime != msg.Time)
                    {
                        // вставка записи в БД  (создание контекста каждый раз практически Не увеличивает время вставки, ~25 мсек.) 
                        try
                        {
                            TimeElapsed te = new TimeElapsed();
                            using (DB.KarstContext db = new KarstContext())
                            {
                                db.AlarmMessages.Add(msg);
                                db.SaveChanges();
                            }
                            AddToDbTime = te.Elapsed();
                        }
                        catch (System.Data.Entity.Core.ProviderIncompatibleException exc)
                        {
                            string errmsg = App.Logger.LogError("CheckAccelExceed ProviderIncompatibleException: Не удается найти MS SQL LocalDB.", exc);
                            MessageBox.Show(errmsg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        // save last alarm datetime to not insert duplicates
                        this.LastAlarmDateTime = msg.Time;

                        // возбудить событие
                        if (NewAlarmAdded != null) NewAlarmAdded(this, EventArgs.Empty);
                    }

                    // обнуляем
                    maxX = maxY = maxZ = 0;
                    exceedIndex = 0;
                }

            }

            LastDbIndex = ToIndex;
        }


        // cache of MaxNsk
        private int _LastNsk = -1;
        public int LastNsk
        {
            get
            {
                if (_LastNsk < 0)
                {
                    if (_LastNsk != -1)
                        App.Logger.Log("Ошибка чтения последнего номера скипа _LastNsk=", Convert.ToString(_LastNsk));   //v1.0.0.15
                    // load in cache from DB for the first time
                    _LastNsk = this.FetchMaxNsk() + 1;
                }
                return _LastNsk;
            }
            set
            {
                if (_LastNsk < 0)
                {
                    App.Logger.Log("Ошибка записи последнего номера скипа _LastNsk=", Convert.ToString(_LastNsk));   //v1.0.0.15
                    // load in cache from DB for the first time
                    _LastNsk = this.FetchMaxNsk() + 1;
                    return;
                }
                _LastNsk = value;
            }
        }

        public int FetchMaxNsk()    
        {
            int Nsk = -1;   //v1.0.0.15
            using (DB.KarstContext db = new KarstContext())
            {
                int? nsk = db.Cycles.Max(msg => (int?)msg.AbsNsk);
                if (nsk == null)
                    Nsk = 0;    //v1.0.0.15
                else Nsk = nsk.Value;
            }
            if (Nsk < 0)    //v1.0.0.15
                Nsk = 0;    //v1.0.0.15
            return Nsk;
        }

        // (OBSOLETE) Get Alarm Messages (from consolidated alarm table) for several cycles 
        public System.Collections.ObjectModel.ObservableCollection<AlarmMessage> DataForCycle(int Nsk, string skipName, string sort = "", int cycles = 1)
        {
            using (DB.KarstContext db = new KarstContext())
            {
                var msgs = from m in db.AlarmMessages
                           where m.SkipName == skipName
                           where m.AbsNsk >= Nsk
                           where m.AbsNsk <  Nsk + cycles
                           select m;

                // сортировка по времени
                if (sort == "timeDesc")
                {
                    msgs = msgs.OrderByDescending(m => m.Time);
                }
                msgs.Load();
                return db.AlarmMessages.Local;
            }
        }

        //public System.Collections.ObjectModel.ObservableCollection<StageLoads> LoadStagesData(int Nsk, int cycles, string skipName, short Direction)
        public IEnumerable<StageLoads> LoadStagesData(int Nsk, int cycles, string skipName, short Direction)
        {
            // return new StageLoads[0];
            using (DB.KarstContext db = new KarstContext())
            { 
                var loadsOnStage = from m in db.StageLoads
                                   where m.SkipName == skipName
                                   where m.AbsNsk >= Nsk
                                   where m.AbsNsk < Nsk + cycles
                                   select m;

                // filter by Direction if it's set
                string where = "";
                if (Direction != 0)
                {
                    loadsOnStage = loadsOnStage.Where(m => m.Direction == Direction);
                    where = " AND Direction=" + Direction; 
                }

                // сортировка by number of skip
                loadsOnStage = loadsOnStage.OrderBy(m => m.AbsNsk);

                string query = "select * from StageLoads where SkipName={0} AND AbsNsk>={1} AND AbsNsk<{2}" + where + " ORDER BY AbsNsk";
                App.Logger.Log("LoadStagesData SQL", String.Format(query, skipName, Nsk, Nsk + cycles));
                TimeElapsed te = new TimeElapsed();

                var res = db.StageLoads.SqlQuery("select * from StageLoads where SkipName=@p0 AND AbsNsk>=@p1 AND AbsNsk<@p2" + where + " ORDER BY AbsNsk", skipName, Nsk, Nsk + cycles).ToList<StageLoads>();

                App.Logger.Log("LoadStagesData SQL: Query time: ", te.Elapsed().ToString());

                return res;


                loadsOnStage.Load();
                return loadsOnStage.ToList<StageLoads>();

                /*  
                // VERY SLOW CODE
                return db.StageLoads.Local;
                */
            }
        }

        public IEnumerable<StageLoads> FilterStagesData(int Nsk, int cycles, string skipName, short Direction, IEnumerable<StageLoads> data)
        {
            var loadsOnStage = from m in data
                                where m.SkipName == skipName
                                where m.AbsNsk >= Nsk
                                where m.AbsNsk < Nsk + cycles
                                select m;

            // filter by Direction if it's set
            if (Direction != 0)
                loadsOnStage = loadsOnStage.Where(m => m.Direction == Direction);

            // сортировка by number of skip
            loadsOnStage = loadsOnStage.OrderBy(m => m.AbsNsk);

            return loadsOnStage;
        }

        public List<StageLoads> DataByStages(IEnumerable<StageLoads> data = null)
        {
            Dictionary<int, StageLoads> stages = new Dictionary<int, StageLoads>();
            foreach (StageLoads stageLoad in data)
            {
                int stageNum = (int)stageLoad.StageNum;
                StageLoads saved;
                if (!stages.TryGetValue(stageNum, out saved))
                {
                    stages.Add(stageNum, stageLoad);
                    // temporarily use NearAlarms to count number of sum arguments
                    stages[stageNum].NearAlarms = 1;
                } else
                {
                    // sum loads
                    saved.X += stageLoad.X;
                    saved.Y += stageLoad.Y;
                    saved.Z += stageLoad.Z;
                    saved.NearAlarms++;
                    // isMissing - only for all records
                    if (saved.IsMissing && !stageLoad.IsMissing)
                    {
                        saved.IsMissing = false;
                    }
                }
            }
            // get Average
            List<StageLoads> result = new List<StageLoads>();
            foreach (KeyValuePair<int, StageLoads> elem in stages)
            {
                StageLoads stage = elem.Value;
                stage.X /= stage.NearAlarms;
                stage.Y /= stage.NearAlarms;
                stage.Z /= stage.NearAlarms;
                result.Add(stage);
            }

            return result;
        }

        // Returns triggered Stages count list in descending order
        public List<StageTriggerCount> GroupByStage(int NskBegin, int NskEnd, string skipName, int alarmValue, string axis = "XY")
        {
            TimeElapsed te = new TimeElapsed();
            App.Logger.Log("GroupByStage Start", String.Format(" skipName: {0}, NskBegin={1}, NskEnd = {2}, alarmValue={3}", skipName, NskBegin, NskEnd, alarmValue));

            using (DB.KarstContext db = new KarstContext())
            {
                var groupedStages = from m in db.StageLoads
                                   where m.SkipName == skipName
                                   where m.AbsNsk >= NskBegin
                                   where m.AbsNsk < NskEnd
                                   where m.X > alarmValue || m.Y > alarmValue
                                   group m by m.StageNum into y
                                   select new StageTriggerCount { StageNum = y.Key, Count = y.Count(),
                                       CountPos = y.Count(sl => sl.Direction == 1),
                                       CountNeg = y.Count(sl => sl.Direction == -1),
                                   };
                // сортировка by number of skip
                groupedStages = groupedStages.OrderByDescending(m => m.Count).ThenByDescending(m => m.StageNum);

                // axis condition
                string axisCondition = "(X > @p3 OR Y > @p3)";
                if (axis == "X")
                {
                    axisCondition = "(X > @p3)";
                } else if (axis == "Y")
                {
                    axisCondition = "(Y > @p3)";                
                }

                string sqlQuery =
                    @"select StageNum, count(*) AS[Count], sum(case when Direction = 1 then 1 else 0 end) CountPos, sum(case when Direction = -1 then 1 else 0 end) CountNeg "+
                    @"from StageLoads where SkipName = @p0 AND AbsNsk >= @p1 AND AbsNsk < @p2 AND " + axisCondition + 
                    @"GROUP BY StageNum ORDER BY [Count] DESC, StageNum DESC";  //v1.0.0.13

                App.Logger.Log("GroupByStage SQL", String.Format(/*groupedStages.ToString() +*/ " skipName: {0}, NskBegin={1}, NskEnd = {2}, alarmValue={3}", skipName, NskBegin, NskEnd, alarmValue));

                var result = db.Database.SqlQuery<StageTriggerCount>(sqlQuery, skipName, NskBegin, NskEnd, alarmValue).ToList();

                App.Logger.Log("GroupByStage SQL: Execution time: ", te.Elapsed().ToString());
                return result;

                //var result = groupedStages.ToList();
            }
        }

        void CombSigs_DataReceived(object sender, EventArgs e)
        {
            // сигнализируем архивирующему потоку о необходимости архивации
            archiveNeededEvent.Set();
        }

        private void AccelInquiryL_OldDataReceived(object sender, DataRecievedEventArgs e)
        {
            ThreadPool.QueueUserWorkItem(new WaitCallback(this.WriteOldData), new WriteParams { state = LoldWriter, e = e });
        }
        private void AccelInquiryL_DataReceived(object sender, DataRecievedEventArgs e)
        {
            ThreadPool.QueueUserWorkItem(new WaitCallback(this.WriteOldData), new WriteParams { state = LactWriter, e = e } );            
        }
        private void AccelInquiryR_OldDataReceived(object sender, DataRecievedEventArgs e)
        {
            ThreadPool.QueueUserWorkItem(new WaitCallback(this.WriteOldData), new WriteParams { state = RoldWriter, e = e });
        }
        private void AccelInquiryR_DataReceived(object sender, DataRecievedEventArgs e)
        {
            ThreadPool.QueueUserWorkItem(new WaitCallback(this.WriteOldData), new WriteParams { state = RactWriter, e = e });
        }

        private void HVInquiry_DataReceived(object sender, DataRecievedEventArgs e)
        {
            ThreadPool.QueueUserWorkItem(new WaitCallback(this.WriteNewData), new WriteParams { state = HVWriter, e = e });
        }

        private void PrepareSigSet(long length)
        {
            this.SigSet = this.PrepareSigSet(this.SigSet, length);
        }

        private InquiredSignals PrepareSigSet(InquiredSignals sigSet, long length)
        {
            if ((sigSet == null) || (sigSet.Length < length))
            {
                sigSet = new InquiredSignals(length);
            }
            return sigSet;
        }

        private void WriteOldData(object o)
        {
            WriteParams p = o as WriteParams;
            if (p == null) return;
            WriterState state = p.state;
            if (state == null) return;
            DataRecievedEventArgs e = p.e;


            while (UpdatableGraphView.SigsDescr == null) Thread.Sleep(50);

            if (DetailedArchiveLogs && !state.Forward)
                App.Logger.Log("WriteOldData", String.Format(
                    "iFrom = {0}; iTO = {1}; NewBlock = {2}; StateForward={3}",
                    e.iFrom, e.iFrom + e.Count, e.NewBlock, state.Forward)
                );


            archiveExecutes.WaitOne();

            try
            {
                // limit count after long delay
                if (e.Count > App.AccelInquiryL.Length / 2)
                {
                    e.iFrom = e.iFrom + e.Count - App.AccelInquiryL.Length / 2;
                    e.Count = App.AccelInquiryL.Length / 2;
                }

                this.PrepareSigSet(e.Count);
                if (e.Count > 0)
                {
                    App.CombSigs.FillArrays(e.iFrom, e.Count, SigSet);
                    Write(e.iFrom, e.Count, SigSet);
                }

                /*
                if (!state.Forward)
                    App.Logger.Log("WriteOldData2", String.Format(
                        "iFrom = {0}; iTO = {1}; NewBlock = {2};",
                        e.iFrom, e.iFrom + e.Count, e.NewBlock)
                    );
                    */
                if (e.NewBlock)
                {
                    // последовательная закачка нарушена - индексы перепрыгнули вперед
                    // анализ на превышение до конца предыдущих данных без 2 сек
                    CheckAccelExceed(state.inq as AccelInquiry, state.ToIndex, ref state.LastDBIndex, true, state.Forward);
                    // переход к началу нового блоку для анализа
                    state.LastDBIndex = (state.Forward) ? e.iFrom : e.iFrom + e.Count;
                }

                // до какого индекса доархивировали
                if (state.Forward)
                    state.ToIndex = e.iFrom + e.Count;
                else
                    state.ToIndex = e.iFrom;

                // ***** ЗАПИСЬ В БД
                // анализируем данные на превышение лимитов
                CheckAccelExceed(state.inq as AccelInquiry, state.ToIndex, ref state.LastDBIndex, false, state.Forward);
                
            }
            catch (SystemException exc)
            {
                if (!(exc is TaskCanceledException))
                {
                    string msg = App.Logger.LogError(
                        String.Format("Archive.WriteOldData: ОШИБКА АРХИВИРОВАНИЯ! iFrom={0}, Count={1}", e.iFrom, e.Count) + exc.StackTrace,
                        exc);
                    //MessageBox.Show(msg + exc.StackTrace, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                archiveExecutes.Set();
            }
        }

        private void WriteNewData(object o)
        {
            WriteParams p = o as WriteParams;
            if (p == null) return;
            WriterState state = p.state;
            if (state == null) return;
            DataRecievedEventArgs e = p.e;

            while (UpdatableGraphView.SigsDescr == null) Thread.Sleep(50);

            archiveExecutes.WaitOne();

            // запись, если с последнего архивирования прошло более 2 сек
            long newToIndex = e.iFrom + e.Count;
            if (state.inq.Indexes2Time(newToIndex - state.ToIndex).TotalSeconds > 2)
            {
                long count = newToIndex - state.ToIndex;
                this.PrepareSigSet(count);
                App.CombSigs.FillArrays(state.ToIndex, count, SigSet);
                Write(state.ToIndex, count, SigSet);

                state.ToIndex = newToIndex;
            }
            archiveExecutes.Set();
        }

        //***************  РАБОТА С ФАЙЛАМИ ***************************

        /// <summary>
        /// Путь для хранения архивных файлов
        /// </summary>
        public string DataPath = @"D:\KarstData";

        public string CopyPath = @"E:\КАРСТ";

        /// <summary>
        /// Возарщает полное имя файла, содержащего данные за указанное время
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public string GetFileNameByTime(DateTime dt)
        {
            // проверка на выход из 30-дневного промежутка
            DateTime tomorrow = DateTime.Now.Date.AddDays(1);
            DateTime lower = tomorrow.AddMonths(-1);
            if ((dt >= tomorrow) || (dt < lower))
                return "out.kar";
            else 
                return DataPath + @"\Data_" + (GetFileNumber(dt).ToString("00")) + ".kar";
        }

        /// <summary>
        /// Возвращает порядковый номер файла
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        private int GetFileNumber(DateTime dt)
        {
            return (dt.Day);
        }

        private int GetIndexInFile(DateTime Time)
        {
            return (int)(Time.TimeOfDay.TotalMilliseconds / dT.TotalMilliseconds);
        }

        // номер файла данных, в который ведется запись
        int oldFileNum = -1;
        // индекс записи в файле
        int indexInFile = -1;
        // объекты для управления файлом
        KarstFile karFile = null;
        BinaryWriter bw = null;
        // структура для записи
        KarFileRecord wrRec = new KarFileRecord();
        // структура для чтения
        KarFileRecord rdRec = new KarFileRecord();

        //short oldV = 0;
        /// <summary>
        /// Запись множества сигналов в Архив, начиная с указанному времени (задаваемого индексом)
        /// </summary>
        /// <param name="FromIndex"></param>
        /// <param name="SigSet"></param>
        private void Write(long FromIndex, long length, InquiredSignals SigSet, UpdateStokesOption replaceOptions = UpdateStokesOption.None)
        {
            if (App.ReadOnlyMode)
                return;
            /*if (DetailedArchiveLogs)
                App.Logger.Log("Arhive.Write", String.Format(
                    "iFrom = {0}; iTO = {1}; length = {2}, replaceOptions={3}",
                    FromIndex, FromIndex + length, length, replaceOptions)
                );*/

            // время начального индекса
            DateTime Time = App.AccelInquiryL.GetIndexTime(FromIndex);

            // first read what we have in archive to update base data But no strokes data
            UpdateStokesOption readOptions = UpdateStokesOption.LeftRight;
            if (replaceOptions == UpdateStokesOption.Left) readOptions = UpdateStokesOption.Right;
            if (replaceOptions == UpdateStokesOption.Right) readOptions = UpdateStokesOption.Left;
            if (replaceOptions == UpdateStokesOption.LeftRight) readOptions = UpdateStokesOption.None;
            this.Read(Time, SigSet, length, readOptions);

            for (long i = 0; i < length; i++)
            {
                if (OpenFileIfNeeded(Time, ref oldFileNum, ref indexInFile, ref karFile, FileAccess.ReadWrite))
                {
                    bw = new BinaryWriter(karFile.Stream);
                }
                else if (i == 0)
                {
                    // файл остался тот же, нужна инициализация
                    indexInFile = GetIndexInFile(Time);
                    karFile.SeekAtRecord(indexInFile);
                }

                try
                {
                    // файл открыт и готов для записи
                    wrRec.Xl = (short)SigSet.Xl[i];
                    wrRec.Yl = (short)SigSet.Yl[i];
                    wrRec.Zl = (short)SigSet.Zl[i];
                    wrRec.Xr = (short)SigSet.Xr[i];
                    wrRec.Yr = (short)SigSet.Yr[i];
                    wrRec.Zr = (short)SigSet.Zr[i];
                    wrRec.H = SigSet.H[i];
                    wrRec.V = (short)SigSet.V[i];
                    wrRec.Xl2 = (short)SigSet.Xl2[i];
                    wrRec.Yl2 = (short)SigSet.Yl2[i];
                    wrRec.Zl2 = (short)SigSet.Zl2[i];
                    wrRec.Xr2 = (short)SigSet.Xr2[i];
                    wrRec.Yr2 = (short)SigSet.Yr2[i];
                    wrRec.Zr2 = (short)SigSet.Zr2[i];
                    wrRec.Write(bw);

                }
                catch(SystemException exc)
                {
                    App.Logger.LogError(String.Format(
                                        "SigSet.Length = {0}; length = {1}, i= {2}, SigSet.Zr[i]= {3}, SigSet.H[i]= {4}, SigSet.V[i]= {5}",
                                        SigSet.Length, length, i, SigSet.Zr[i], SigSet.H[i], SigSet.V[i]) + exc.StackTrace, exc
                                    );
                }

                //if (Math.Abs(wrRec.V - oldV) > 20)
                //    oldV = (short)(oldV + 1);
                //oldV = wrRec.V;

                // временная метка следующего индекса
                Time = Time.Add(dT);
                indexInFile++;
            }
            karFile.Stream.Flush();


            // uncomment this to see in Explorer file size changing
            //karFile.Close();
            //oldFileNum = -1;
        }

        /// <summary>
        /// Чтение сигналов из Архива, начиная с заданного времени 
        /// </summary>
        /// <param name="Time"></param>
        /// <param name="Period"></param>
        /// <returns></returns>
        public InquiredSignals Read(DateTime Time, TimeSpan Period)
        {
            int Length = (int)(Period.Ticks / dT.Ticks);
            // создание массивов
            InquiredSignals SigSet = new InquiredSignals(Length);

            if (Read(Time, SigSet))
                return SigSet;
            else
                return null;
        }

        public bool Read(DateTime Time, InquiredSignals SigSet, long Length = -1, UpdateStokesOption readSubset = UpdateStokesOption.All)
        {
            // предполагаемая длина массивов данных
            if (Length < 0) Length = SigSet.Length;

            int readFileNum = -1;
            KarstFile karReadFile = null;
            int indexInReadFile = -1;

            BinaryReader br = null;
            long i = 0;
            try
            {
                for (i = 0; i < Length; i++)
                {
                    // пробуем открыть нужный файл
                    if (OpenFileIfNeeded(Time, ref readFileNum, ref indexInReadFile, ref karReadFile, FileAccess.Read))
                        br = new BinaryReader(karReadFile.Stream);
                    // файл не открывается, ошибка (karReadFile=null)
                    if (karReadFile == null) break;

                    // чтение очередной записи
                    rdRec.Read(br);
                    if (readSubset == UpdateStokesOption.All)
                    {
                        SigSet.Xl[i] = rdRec.Xl;
                        SigSet.Yl[i] = rdRec.Yl;
                        SigSet.Zl[i] = rdRec.Zl;
                        SigSet.Xr[i] = rdRec.Xr;
                        SigSet.Yr[i] = rdRec.Yr;
                        SigSet.Zr[i] = rdRec.Zr;
                        SigSet.H[i] = rdRec.H;
                        SigSet.V[i] = rdRec.V;
                        SigSet.H2[i] = App.HVInquiry.OtherH(rdRec.H);
                    }
                    if (readSubset == UpdateStokesOption.All || readSubset == UpdateStokesOption.Left || readSubset == UpdateStokesOption.LeftRight)
                    {
                        SigSet.Xl2[i] = rdRec.Xl2;
                        SigSet.Yl2[i] = rdRec.Yl2;
                        SigSet.Zl2[i] = rdRec.Zl2;
                    }
                    if (readSubset == UpdateStokesOption.All || readSubset == UpdateStokesOption.Right || readSubset == UpdateStokesOption.LeftRight)
                    {
                        SigSet.Xr2[i] = rdRec.Xr2;
                        SigSet.Yr2[i] = rdRec.Yr2;
                        SigSet.Zr2[i] = rdRec.Zr2;
                    }

                    // временная метка следующего индекса
                    Time = Time.Add(dT);
                    indexInFile++;
                }
            }
            catch (EndOfStreamException)
            {

            }

            // встретился конец файла - остаток данных заполняем нулями
            if (readSubset == UpdateStokesOption.All)
            {
                //if (i > 0)
                for (; i < Length; i++)
                    for (int j = 0; j < SigSet.SigsCount; j++)
                        SigSet[j][i] = 0;
            }

            if (karReadFile != null) karReadFile.Close();
            // если вообще ничего не считалось - возвращаем Null
            if (i > 0) return true;
            else return false;
        }

        private bool OpenFileIfNeeded(DateTime Time, ref int oldFileNum, ref int indexInFile, ref KarstFile karFile, FileAccess fileAccess)
        {
            // определяем индекс файла, в кот. нужно писать
            int fileNum = GetFileNumber(Time);
            // если файл изменился, открываем/создаем нужный (Это происходит в первый цикл for)
            if (fileNum != oldFileNum)
            {
                /*if (DetailedArchiveLogs)
                {
                    App.Logger.Log("Arhive.OpenFileIfNeeded", String.Format(
                        "File Changed from {0} to {1}", oldFileNum, fileNum)
                    );
                }*/

                // закрыть предыдущий файл, если нужно
                if (karFile != null) karFile.Close();
                karFile = null; // дескриптор нового файла

                string FileName = GetFileNameByTime(Time);

                // индекс записи в файле
                indexInFile = GetIndexInFile(Time);
                if ((indexInFile > 0) || (fileAccess == FileAccess.Read))
                {
                    // пробуем открыть существующий файл
                    try
                    {
                        karFile = KarstFile.Load(FileName, fileAccess);
                    }
                    catch (SystemException)
                    {
                        if (fileAccess == FileAccess.Read) return false;    // karFile = null
                            // файл открывался для чтения, но не открылся
                    }
                    // если файл открылся, проверить его дату: при несовпадении создаем новый файл (старый закрываем)
                    if (karFile != null && karFile.Date != Time.Date)
                    {
                        karFile.Close();
                        karFile = null;
                        // если файл открывался для чтения, возвращаем ошибку - не смогли найти файл по дате
                        if (fileAccess == FileAccess.Read) return false;    // karFile = null
                    }
                    // смещаемся, куда требуется
                    if (karFile != null) karFile.SeekAtRecord(indexInFile);
                }
                // если файл открывался для записи, проверить его дату: при несовпадении создаем новый файл (старый закрываем)
                // если файл открывается для записи, возможно нужно создать новый файл (индекс записи = 0)
                if (karFile == null && (fileAccess & FileAccess.Write) > 0)
                {
                    // инициализируем объект файла
                    Properties.Settings Settings = Karst.Properties.Settings.Default;
                    karFile = new KarstFile(Time.Date, dT, UpdatableGraphView.SigsDescr, 
                        (int)(Settings.H0 * 1000), (int)(Settings.HL * 1000));
                    // создаем новый файл
                    karFile.CreateNewFile(FileName);
                }
                oldFileNum = fileNum;
                return true;
            }
            return false;
        }

    }
}
