using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace Karst.DB
{
    public class KarstContext : DbContext
    {
        public static string DataPath;
        public static string DataSource = @"(localdb)\v11.0";     // mssql express
        // TODO: ПОДЛКЮЧЕНИЕ К БД ТЕПЕРЬ В НАСТРОЙКАХ !!!
        //public static string DataSource = @"(localdb)\MSSQLLocalDB";  // mssql enterprise
        public static string DbName = "Karst.DB.KarstContext";
        //public static string DbName = "Karst.DB.v2";

        // connection string that overrides other settings
        public static string ConnectionString;

        public DbSet<AlarmMessage> AlarmMessages { get; set; }

        public DbSet<Cycle> Cycles { get; set; }

        public DbSet<StageLoads> StageLoads { get; set; }

        public DbSet<Battery> Batteries { get; set; }   //v1.0.0.39

        public KarstContext(string connectionString) 
            : base(connectionString)
        { 
        }

        public static string BuildConnectionString()
        {
            ConnectionString = @"Data Source=" + DataSource + ";Initial Catalog=" + DbName + ";Integrated Security=True;AttachDbFileName=" + DataPath + @"\" + DbName + ".mdf;MultipleActiveResultSets=True";
            return ConnectionString;
        }

        public KarstContext()
            : base(ConnectionString)
        {
            // set timeout in seconds
            ((IObjectContextAdapter)this).ObjectContext.CommandTimeout = 60;

            try
            {

            }
            catch (Exception e)
            {
                MessageBox.Show("ОШИБКА при подключении к БД" + e.ToString(), "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                //throw e;
            }
        }

        public override int SaveChanges()
        {
            //if (NewDataAdded != null) NewDataAdded(this, EventArgs.Empty);
            try
            {
                return base.SaveChanges();
            }
            catch (Exception exc)   //v1.0.0.13
            {
                App.Logger.LogError("Ошибка сохранения в базу.", exc);
                return 0;
            }
            //return 0;
        }
    }
}
