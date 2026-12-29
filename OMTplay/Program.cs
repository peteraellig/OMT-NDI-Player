namespace OMTplay
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            // An error in one click or timer is logged; the picture on air goes on.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => AppLog.Error("Window", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                AppLog.Write("CRASH " + e.ExceptionObject);
            AppLog.Write("start " + Application.ProductVersion.Split('+')[0]);
            SettingsStore.Load();
            ProcessTuning.ApplyToProcess();
            Application.Run(new Form1());
            AppLog.Write("end");
        }
    }
}