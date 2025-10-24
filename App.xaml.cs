using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Contract_Monthly_Claim_System.Models;
using MonthlyClaimSystem;

namespace Contract_Monthly_Claim_System
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static User CurrentUser { get; set; }
        public static DataManager DataManager { get; private set; }
        public static FileStorageManager FileStorageManager { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DataManager = new DataManager();
            FileStorageManager = new FileStorageManager();
        }
    }
}
