using System;
using BWERevitPlugin.UI;

namespace BWERevitPlugin.Core.Security
{
#if EXPIRATION_ENABLED
    /// <summary>
    /// Handles all time-based expiration logic for BWE Revit Plugin
    /// Only compiled when EXPIRATION_ENABLED is defined
    /// </summary>
    public static class ExpirationManager
    {
        // CONFIGURATION - Change these dates as needed
        private static readonly DateTime EXPIRATION_DATE = new DateTime(2026, 11, 30, 23, 59, 59);
        private static readonly int WARNING_DAYS = 60;
        private static readonly int CRITICAL_WARNING_DAYS = 14;
        
        /// <summary>
        /// Check if the plugin should be allowed to run
        /// </summary>
        public static bool IsPluginValid()
        {
            var now = DateTime.Now;
            
            // If we're past expiration, block execution
            if (now > EXPIRATION_DATE)
            {
                ShowExpirationMessage();
                return false;
            }
            
            // Show warnings if we're approaching expiration
            var daysRemaining = (EXPIRATION_DATE - now).Days;
            
            if (daysRemaining <= CRITICAL_WARNING_DAYS)
            {
                ShowCriticalWarning(daysRemaining);
            }
            else if (daysRemaining <= WARNING_DAYS)
            {
                ShowWarning(daysRemaining);
            }
            
            return true;
        }
        
        /// <summary>
        /// Get expiration information for display in About dialog
        /// </summary>
        public static ExpirationInfo GetExpirationInfo()
        {
            var now = DateTime.Now;
            var daysRemaining = (EXPIRATION_DATE - now).Days;
            
            return new ExpirationInfo
            {
                ExpirationDate = EXPIRATION_DATE,
                DaysRemaining = Math.Max(0, daysRemaining),
                IsExpired = now > EXPIRATION_DATE,
                IsInWarningPeriod = daysRemaining <= WARNING_DAYS,
                IsInCriticalPeriod = daysRemaining <= CRITICAL_WARNING_DAYS,
                StatusMessage = GetStatusMessage(daysRemaining, now > EXPIRATION_DATE)
            };
        }
        
        private static string GetStatusMessage(int daysRemaining, bool isExpired)
        {
            if (isExpired)
                return "❌ Expired - Contact IT";
            else if (daysRemaining <= CRITICAL_WARNING_DAYS)
                return "🔴 Expiring Very Soon";
            else if (daysRemaining <= WARNING_DAYS)
                return "⚠️ Expiring Soon";
            else
                return "✅ Active";
        }
        
        private static void ShowExpirationMessage()
        {
            ThemedMessageBox.ShowError(
                "BWE Plugin Expired",
                $"This BWE Revit Plugin has expired.\n\n" +
                $"Expiration Date: {EXPIRATION_DATE:yyyy-MM-dd}\n\n" +
                $"Please contact BWE IT administrator for an updated version.\n" +
                $"Email: support@bw-engineering.com"
            );
        }
        
        private static void ShowCriticalWarning(int daysRemaining)
        {
            ThemedMessageBox.ShowWarning(
                "BWE Plugin Expiring Soon",
                $"⚠️ URGENT: This BWE Revit Plugin will expire in {daysRemaining} day(s).\n\n" +
                $"Expiration Date: {EXPIRATION_DATE:yyyy-MM-dd}\n\n" +
                $"Please contact your IT administrator for an updated version.\n" +
                $"Email: support@bw-engineering.com"
            );
        }
        
        private static void ShowWarning(int daysRemaining)
        {
            ThemedMessageBox.ShowInfo(
                "BWE Plugin Expiration Notice",
                $"This BWE Revit Plugin will expire in {daysRemaining} day(s).\n\n" +
                $"Expiration Date: {EXPIRATION_DATE:yyyy-MM-dd}\n\n" +
                $"An updated version will be available before expiration.\n" +
                $"Contact: support@bw-engineering.com if you have questions."
            );
        }
    }
    
    /// <summary>
    /// Information about plugin expiration status
    /// </summary>
    public class ExpirationInfo
    {
        public DateTime ExpirationDate { get; set; }
        public int DaysRemaining { get; set; }
        public bool IsExpired { get; set; }
        public bool IsInWarningPeriod { get; set; }
        public bool IsInCriticalPeriod { get; set; }
        public string StatusMessage { get; set; }
    }
#endif
}