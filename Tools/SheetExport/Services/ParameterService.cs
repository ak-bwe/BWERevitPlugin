using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BWERevitPlugin.Tools.SheetExport.Models;

namespace BWERevitPlugin.Tools.SheetExport.Services
{
    /// <summary>
    /// Service for discovering and extracting parameters from sheets
    /// </summary>
    public class ParameterService
    {
        private readonly Document _doc;

        public ParameterService(Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        }

        /// <summary>
        /// Get all available parameters from a collection of sheets
        /// Returns parameters that exist in at least one sheet
        /// </summary>
        public List<ParameterInfo> GetAvailableParameters(List<SheetInfo> sheets)
        {
            DebugLogger.Debug("Discovering available parameters...");

            var parameters = new Dictionary<string, ParameterInfo>();

            if (sheets == null || !sheets.Any())
            {
                DebugLogger.Warning("No sheets provided for parameter discovery");
                return new List<ParameterInfo>();
            }

            // Sample first sheet to get initial parameter list
            var firstSheet = sheets.First();

            foreach (var kvp in firstSheet.Parameters)
            {
                var paramName = kvp.Key;

                if (!parameters.ContainsKey(paramName))
                {
                    parameters[paramName] = new ParameterInfo
                    {
                        Name = paramName,
                        IsTypeParameter = paramName.StartsWith("[Type]"),
                        OccurrenceCount = 1,
                        SampleValue = kvp.Value
                    };
                }
            }

            // Count occurrences in remaining sheets
            foreach (var sheet in sheets.Skip(1))
            {
                foreach (var kvp in sheet.Parameters)
                {
                    var paramName = kvp.Key;

                    if (parameters.ContainsKey(paramName))
                    {
                        parameters[paramName].OccurrenceCount++;
                    }
                    else
                    {
                        parameters[paramName] = new ParameterInfo
                        {
                            Name = paramName,
                            IsTypeParameter = paramName.StartsWith("[Type]"),
                            OccurrenceCount = 1,
                            SampleValue = kvp.Value
                        };
                    }
                }
            }

            var result = parameters.Values.OrderByDescending(p => p.OccurrenceCount)
                                          .ThenBy(p => p.Name)
                                          .ToList();

            DebugLogger.Debug($"Discovered {result.Count} unique parameters");
            return result;
        }

        /// <summary>
        /// Get parameters that are common to ALL sheets (100% occurrence)
        /// </summary>
        public List<ParameterInfo> GetCommonParameters(List<SheetInfo> sheets)
        {
            if (sheets == null || !sheets.Any())
                return new List<ParameterInfo>();

            var allParams = GetAvailableParameters(sheets);
            var sheetCount = sheets.Count;

            var commonParams = allParams.Where(p => p.OccurrenceCount == sheetCount).ToList();

            DebugLogger.Debug($"Found {commonParams.Count} common parameters (present in all {sheetCount} sheets)");
            return commonParams;
        }

        /// <summary>
        /// Get built-in system parameters that are always available
        /// </summary>
        public List<ParameterInfo> GetBuiltInParameters()
        {
            var builtInParams = new List<ParameterInfo>
            {
                new ParameterInfo { Name = "Sheet Number", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Sheet Name", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Current Revision", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Current Revision Date", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Current Revision Description", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Current Revision Issued By", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Current Revision Issued To", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Sheet Issue Date", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Approved By", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Checked By", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Designed By", IsBuiltIn = true, Category = "System" },
                new ParameterInfo { Name = "Drawn By", IsBuiltIn = true, Category = "System" }
            };

            return builtInParams;
        }

        /// <summary>
        /// Group parameters by category for better UI organization
        /// </summary>
        public Dictionary<string, List<ParameterInfo>> GroupParametersByCategory(List<ParameterInfo> parameters)
        {
            var grouped = new Dictionary<string, List<ParameterInfo>>();

            foreach (var param in parameters)
            {
                var category = DetermineParameterCategory(param);

                if (!grouped.ContainsKey(category))
                {
                    grouped[category] = new List<ParameterInfo>();
                }

                grouped[category].Add(param);
            }

            return grouped;
        }

        /// <summary>
        /// Determine parameter category based on naming patterns
        /// </summary>
        private string DetermineParameterCategory(ParameterInfo param)
        {
            if (param.IsBuiltIn)
                return "Built-In Parameters";

            if (param.IsTypeParameter)
                return "Type Parameters";

            // Check for IFC parameters
            if (param.Name.StartsWith("Ifc", StringComparison.OrdinalIgnoreCase))
                return "IFC Parameters";

            // Check for common prefixes
            if (param.Name.Contains("Project"))
                return "Project Information";

            if (param.Name.Contains("Identity"))
                return "Identity Data";

            // Default to project parameters
            return "Project Parameters";
        }

        /// <summary>
        /// Get sample values for parameters from first sheet
        /// Used for naming preview
        /// </summary>
        public Dictionary<string, string> GetSampleValues(List<SheetInfo> sheets)
        {
            var samples = new Dictionary<string, string>();

            if (sheets == null || !sheets.Any())
                return samples;

            var firstSheet = sheets.First();

            foreach (var kvp in firstSheet.Parameters)
            {
                samples[kvp.Key] = kvp.Value;
            }

            return samples;
        }

        /// <summary>
        /// Validate that a parameter exists in the given sheets
        /// </summary>
        public bool ParameterExists(List<SheetInfo> sheets, string parameterName)
        {
            if (sheets == null || !sheets.Any() || string.IsNullOrEmpty(parameterName))
                return false;

            return sheets.Any(s => s.Parameters.ContainsKey(parameterName));
        }

        /// <summary>
        /// Get parameter occurrence rate (percentage of sheets that have this parameter)
        /// </summary>
        public double GetParameterOccurrenceRate(List<SheetInfo> sheets, string parameterName)
        {
            if (sheets == null || !sheets.Any() || string.IsNullOrEmpty(parameterName))
                return 0.0;

            var sheetsWithParam = sheets.Count(s => s.Parameters.ContainsKey(parameterName));
            return (double)sheetsWithParam / sheets.Count * 100.0;
        }

        /// <summary>
        /// Search parameters by name (case-insensitive)
        /// </summary>
        public List<ParameterInfo> SearchParameters(List<ParameterInfo> parameters, string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
                return parameters;

            var search = searchText.Trim().ToLowerInvariant();

            return parameters.Where(p =>
                p.Name.ToLowerInvariant().Contains(search)
            ).ToList();
        }

        /// <summary>
        /// Get recommended parameters for sheet naming
        /// (parameters that are common and have meaningful values)
        /// </summary>
        public List<ParameterInfo> GetRecommendedNamingParameters(List<SheetInfo> sheets)
        {
            var commonParams = GetCommonParameters(sheets);

            // Priority order for naming
            var priorityParams = new[]
            {
                "Sheet Number",
                "Sheet Name",
                "Current Revision",
                "Discipline",
                "Phase",
                "Project Number",
                "Building Name"
            };

            var recommended = new List<ParameterInfo>();

            // Add priority parameters first if they exist
            foreach (var priorityName in priorityParams)
            {
                var param = commonParams.FirstOrDefault(p =>
                    p.Name.Equals(priorityName, StringComparison.OrdinalIgnoreCase));

                if (param != null)
                {
                    recommended.Add(param);
                }
            }

            return recommended;
        }
    }

    /// <summary>
    /// Information about a parameter
    /// </summary>
    public class ParameterInfo
    {
        public string Name { get; set; }
        public bool IsTypeParameter { get; set; }
        public bool IsBuiltIn { get; set; }
        public string Category { get; set; }
        public int OccurrenceCount { get; set; }
        public string SampleValue { get; set; }

        public ParameterInfo()
        {
            Name = string.Empty;
            IsTypeParameter = false;
            IsBuiltIn = false;
            Category = "Project Parameters";
            OccurrenceCount = 0;
            SampleValue = string.Empty;
        }

        public string DisplayName
        {
            get
            {
                if (IsTypeParameter)
                    return Name; // Already has [Type] prefix
                return Name;
            }
        }

        public string OccurrenceInfo(int totalSheets)
        {
            if (totalSheets == 0)
                return "0%";

            var percentage = (double)OccurrenceCount / totalSheets * 100.0;
            return $"{percentage:F0}% ({OccurrenceCount}/{totalSheets})";
        }

        public override string ToString()
        {
            return DisplayName;
        }
    }
}