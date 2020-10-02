using Karst.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    /**
     * "На одном и том же ярусе (+- 1 или 2 яруса = ForbidStrokesDelta) 
     * произошло ForbidStokesCount ударов за последние ForbidStrokesCycles циклов 
     * в желтой/красной (=ForbidStrokesThresholdValue) зоне"
     * 
     */
    public class ForbidAnalyzer
    {

        public int ForbidStrokesCycles;
        public int ForbidStokesCount;
        public int ForbidStrokesDelta;
        public int ForbidStrokesThresholdValue;

        private object lockObj = new object();
        private Dictionary<int, List<StageLoads>> StorkesArchive = new Dictionary<int, List<StageLoads>>();

        private Dictionary<string, StartForbiddenWindow> AlarmWindows = new Dictionary<string, StartForbiddenWindow>();

        public List<int> MutedStages = new List<int>();

        public ForbidAnalyzer()
        {
            this.ForbidStrokesCycles = App.Settings.ForbidStrokesCycles;
            this.ForbidStokesCount = App.Settings.ForbidStokesCount;
            this.ForbidStrokesDelta = App.Settings.ForbidStrokesDelta;

            int threshold = App.Settings.AccelAlarmLimit;   // Red zone by default
            string set = App.Settings.ForbidStrokesThreshold.ToUpper();
            if (set == "Y")
            {
                threshold = App.Settings.AccelWarningLevel;
            } else if (set == "R")
            {
                threshold = App.Settings.AccelAlarmLimit;
            } else
            {
                Int32.TryParse(set, out threshold);
            }

            this.ForbidStrokesThresholdValue = threshold;

            App.DioInquiry.OnRevisionMode += DioInquiry_OnRevisionMode;
            App.DioInquiry.OnRevisionModeEnd += DioInquiry_OnRevisionModeEnd;
        }

        public void AddWarningStage(StageLoads stageLoad)
        {
            int nsk = stageLoad.AbsNsk;
            lock (lockObj)
            {
                if (!StorkesArchive.ContainsKey(nsk))
                {
                    // create new List
                    StorkesArchive.Add(nsk, new List<StageLoads>());
                }
                // add to dict
                StorkesArchive[nsk].Add(stageLoad);
            }
        }

        public void AddExclusion(int StageNum)
        {
            lock (MutedStages)
            {
                // applying delta to mute group of stages
                for (int i = StageNum - this.ForbidStrokesDelta; i <= StageNum + this.ForbidStrokesDelta; i++)
                {
                    this.MutedStages.Add(i);
                }
            }
        }

        public void ClearExclusion()
        {
            lock (MutedStages)
            {
                this.MutedStages.Clear();
            }
        }

        public void RemoveOldCycles(int AbsNsk)
        {
            int outdatedCycle = AbsNsk - this.ForbidStrokesCycles;
            // loop over keys and removed <=
            lock (lockObj)
            {
                foreach (int nsk in StorkesArchive.Keys.ToList())
                {
                    if (nsk <= outdatedCycle)
                    {
                        StorkesArchive.Remove(nsk);
                    }
                }
            }
        }

        public bool TestStageToTrigger(StageLoads stageLoad)
        {
            // if stage is muted = do not analyze
            lock (MutedStages)
            {
                if (MutedStages.Contains(stageLoad.StageNum)) return false;
            }

            // TODO: DEBUG: This stageLoad must trigger
            if (Math.Max(stageLoad.X, stageLoad.Y) < this.ForbidStrokesThresholdValue)  //stageLoad.Z?
            {
                return false;
            }

            int count = 0;
            lock (lockObj)
            {
                foreach (int nsk in StorkesArchive.Keys)
                {
                    int countInCycle = StorkesArchive[nsk].Count((stroke) =>
                        // count exceeding of ForbidStrokesThresholdValue ...
                        Math.Max(stroke.X, stroke.Y) >= this.ForbidStrokesThresholdValue    
                        && stroke.Z > App.Settings.AccelWarningLevel //stageLoad.Z накладываем запрет только при наличии желтого уровня по ускорению Z
                                                                       // ... for near stages
                        && Math.Abs(stroke.StageNum - stageLoad.StageNum) <= this.ForbidStrokesDelta
                        // and same skip name
                        && stroke.SkipName == stageLoad.SkipName
                    );
                    count += countInCycle;
                }
            }

            return (count >= this.ForbidStokesCount);
        }

        public void ProcessCycle(int AbsNsk, string SkipName)
        {
            this.RemoveOldCycles(AbsNsk);

            lock (lockObj)
            {
                if (!StorkesArchive.ContainsKey(AbsNsk)) return;
                // analyze warnings for specified AbsNsk
                foreach (StageLoads warningStage in StorkesArchive[AbsNsk])
                {
                    // skip other vessel's strkes
                    if (warningStage.SkipName != SkipName) continue;

                    if (this.TestStageToTrigger(warningStage))
                    {
                        // show alarm window, turn on Forbidden bit, save event in DB

                        // save event in DB
                        this.saveEventInDb("F", warningStage);

                        var dispatcher = App.MainWindowInstance.Dispatcher;
                        dispatcher.InvokeAsync(() =>
                        {
                            if (dispatcher.HasShutdownStarted) return;

                            this.showAlarmWindow(warningStage);
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Saves event in AlarmStage table (forbid start / close / acknowledgement)
        /// </summary>
        /// <param name="EventName">F | C | A</param>
        /// <param name="warningStage"></param>
        public void saveEventInDb(string EventName, StageLoads warningStage)
        {
            // записываем в БД
            AlarmMessage msg = new AlarmMessage()
            {
                MsgType = EventName,
                X = warningStage.X,
                Y = warningStage.Y,
                Z = warningStage.Z,
                Xalm = warningStage.X > this.ForbidStrokesThresholdValue,
                Yalm = warningStage.Y > this.ForbidStrokesThresholdValue,
                Zalm = warningStage.Z > this.ForbidStrokesThresholdValue,
                SkipName = warningStage.SkipName,
                Time = DateTime.Now,
                Vsk = warningStage.Vsk,
                Hsk = HVInquiry.GetHofStage(warningStage.StageNum),
                AbsNsk = warningStage.AbsNsk,
            };
            using (DB.KarstContext db = new KarstContext())
            {
                db.AlarmMessages.Add(msg);
                db.SaveChanges();
            }
        }

        private void showAlarmWindow(StageLoads warningStage)
        {
            lock (AlarmWindows)
            {
                string key = warningStage.HumanSkipName + warningStage.StageNum.ToString();

                StartForbiddenWindow window;
                if (AlarmWindows.ContainsKey(key))
                {
                    // get previous window to not create duplicates
                    window = AlarmWindows[key];
                }
                else
                {
                    window = new StartForbiddenWindow();
                    AlarmWindows.Add(key, window);
                    // assign MainWindow as Owner
                    window.Owner = App.MainWindowInstance;
                    window.SkipName = warningStage.HumanSkipName;
                    window.StageNum = warningStage.StageNum;
                    window.warningStage = warningStage;
                }
                window.Show();
                window.Activate();
            }
        }


        private void DioInquiry_OnRevisionMode(object sender, EventArgs e)
        {
            // Triggers only once on switching to Revision Mode

            // Clear mutes
            this.ClearExclusion();

            // Reg event in table
            AlarmMessage msg = new AlarmMessage()
            {
                MsgType = "R",
                X = 0,
                Y = 0,
                Z = 0,
                Xalm = false,
                Yalm = false,
                Zalm = false,
                SkipName = "-",
                Time = DateTime.Now,
                Vsk = App.HVInquiry.Vl_last,
                Hsk = App.HVInquiry.Hl_last,
                AbsNsk = App.Archive.LastNsk,
            };
            using (DB.KarstContext db = new KarstContext())
            {
                db.AlarmMessages.Add(msg);
                db.SaveChanges();
            }
        }

        private void DioInquiry_OnRevisionModeEnd(object sender, EventArgs e)
        {
            // Triggers only once on switching From Revision Mode

            // Just reg event in table
            AlarmMessage msg = new AlarmMessage()
            {
                MsgType = "W",
                X = 0,
                Y = 0,
                Z = 0,
                Xalm = false,
                Yalm = false,
                Zalm = false,
                SkipName = "-",
                Time = DateTime.Now,
                Vsk = App.HVInquiry.Vl_last,
                Hsk = App.HVInquiry.Hl_last,
                AbsNsk = App.Archive.LastNsk,
            };
            using (DB.KarstContext db = new KarstContext())
            {
                db.AlarmMessages.Add(msg);
                db.SaveChanges();
            }
        }

    }
}
