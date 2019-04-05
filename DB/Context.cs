using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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

        public DbSet<AlarmMessage> AlarmMessages { get; set; }

        public DbSet<Cycle> Cycles { get; set; }

        public DbSet<StageLoads> StageLoads { get; set; }

        public KarstContext(string connectionString) 
            : base(connectionString)
        { 
        }

        public KarstContext()
            : base(@"Data Source=" + DataSource + ";Initial Catalog=" + DbName + ";Integrated Security=True;AttachDbFileName=" + DataPath + @"\" + DbName + ".mdf;MultipleActiveResultSets=True")
        {
            
        }

        public override int SaveChanges()
        {
            //if (NewDataAdded != null) NewDataAdded(this, EventArgs.Empty);

            return base.SaveChanges();
            //return 0;
        }
    }
}
