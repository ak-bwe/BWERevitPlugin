using System;
using System.Collections.Generic;
using System.Linq;

namespace BWERevitPlugin.Tools.SheetExport.Models
{
    /// <summary>
    /// Defines naming rules for exported files using parameter tokens
    /// </summary>
    public class NamingRule
    {
        /// <summary>
        /// Ordered list of parameter tokens to include in filename
        /// </summary>
        public List<NamingToken> Tokens { get; set; }

        /// <summary>
        /// Global separator between tokens (e.g., "_", "-", " ", "")
        /// </summary>
        public string Separator { get; set; }

        /// <summary>
        /// File extension (e.g., ".pdf", ".dwg")
        /// Will be added automatically during export
        /// </summary>
        public string FileExtension { get; set; }

        public NamingRule()
        {
            Tokens = new List<NamingToken>();
            Separator = "_";
            FileExtension = string.Empty;
        }

        /// <summary>
        /// Create a deep copy of this naming rule
        /// </summary>
        public NamingRule Clone()
        {
            var clone = new NamingRule
            {
                Separator = this.Separator,
                FileExtension = this.FileExtension
            };

            foreach (var token in this.Tokens)
            {
                clone.Tokens.Add(new NamingToken
                {
                    ParameterName = token.ParameterName,
                    Prefix = token.Prefix,
                    Suffix = token.Suffix,
                    Order = token.Order
                });
            }

            return clone;
        }

        /// <summary>
        /// Add a parameter token to the naming rule
        /// </summary>
        public void AddToken(string parameterName, string prefix = "", string suffix = "")
        {
            if (string.IsNullOrWhiteSpace(parameterName))
                throw new ArgumentException("Parameter name cannot be empty", nameof(parameterName));

            Tokens.Add(new NamingToken
            {
                ParameterName = parameterName,
                Prefix = prefix ?? string.Empty,
                Suffix = suffix ?? string.Empty,
                Order = Tokens.Count
            });
        }

        /// <summary>
        /// Remove a token at specified index
        /// </summary>
        public void RemoveToken(int index)
        {
            if (index >= 0 && index < Tokens.Count)
            {
                Tokens.RemoveAt(index);
                ReorderTokens();
            }
        }

        /// <summary>
        /// Move token up in order (decrease index)
        /// </summary>
        public void MoveTokenUp(int index)
        {
            if (index > 0 && index < Tokens.Count)
            {
                var token = Tokens[index];
                Tokens.RemoveAt(index);
                Tokens.Insert(index - 1, token);
                ReorderTokens();
            }
        }

        /// <summary>
        /// Move token down in order (increase index)
        /// </summary>
        public void MoveTokenDown(int index)
        {
            if (index >= 0 && index < Tokens.Count - 1)
            {
                var token = Tokens[index];
                Tokens.RemoveAt(index);
                Tokens.Insert(index + 1, token);
                ReorderTokens();
            }
        }

        /// <summary>
        /// Update token order values after reordering
        /// </summary>
        private void ReorderTokens()
        {
            for (int i = 0; i < Tokens.Count; i++)
            {
                Tokens[i].Order = i;
            }
        }

        /// <summary>
        /// Clear all tokens
        /// </summary>
        public void ClearTokens()
        {
            Tokens.Clear();
        }

        /// <summary>
        /// Validate the naming rule
        /// </summary>
        public (bool isValid, string errorMessage) Validate()
        {
            if (Tokens == null || Tokens.Count == 0)
            {
                return (false, "At least one parameter token is required");
            }

            // Check for duplicate parameters
            var duplicates = Tokens.GroupBy(t => t.ParameterName)
                                  .Where(g => g.Count() > 1)
                                  .Select(g => g.Key)
                                  .ToList();

            if (duplicates.Any())
            {
                return (false, $"Duplicate parameters found: {string.Join(", ", duplicates)}");
            }

            return (true, string.Empty);
        }

        /// <summary>
        /// Generate filename from sheet info using this naming rule
        /// </summary>
        public string GenerateFileName(SheetInfo sheet)
        {
            if (sheet == null)
                throw new ArgumentNullException(nameof(sheet));

            var parts = new List<string>();

            foreach (var token in Tokens.OrderBy(t => t.Order))
            {
                var value = sheet.GetParameter(token.ParameterName);

                if (!string.IsNullOrEmpty(value))
                {
                    var part = $"{token.Prefix}{value}{token.Suffix}";
                    parts.Add(part);
                }
            }

            if (parts.Count == 0)
            {
                // Fallback to sheet number if no parameters yielded values
                return SanitizeFileName($"{sheet.SheetNumber}{FileExtension}");
            }

            var fileName = string.Join(Separator, parts);
            return SanitizeFileName(fileName + FileExtension);
        }

        /// <summary>
        /// Generate preview filename using sample values
        /// </summary>
        public string GeneratePreview(Dictionary<string, string> sampleValues)
        {
            if (sampleValues == null || sampleValues.Count == 0)
            {
                return "[Preview will appear here]";
            }

            var parts = new List<string>();

            foreach (var token in Tokens.OrderBy(t => t.Order))
            {
                if (sampleValues.TryGetValue(token.ParameterName, out string value) && !string.IsNullOrEmpty(value))
                {
                    var part = $"{token.Prefix}{value}{token.Suffix}";
                    parts.Add(part);
                }
                else
                {
                    // Show placeholder if value not available
                    parts.Add($"{token.Prefix}[{token.ParameterName}]{token.Suffix}");
                }
            }

            if (parts.Count == 0)
                return "[No tokens defined]";

            return string.Join(Separator, parts) + FileExtension;
        }

        /// <summary>
        /// Sanitize filename to remove invalid characters
        /// </summary>
        private string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return "Unnamed";

            // Invalid filename characters
            var invalidChars = System.IO.Path.GetInvalidFileNameChars();

            foreach (var c in invalidChars)
            {
                fileName = fileName.Replace(c, '_');
            }

            // Remove multiple consecutive underscores
            while (fileName.Contains("__"))
            {
                fileName = fileName.Replace("__", "_");
            }

            // Trim underscores from start and end
            fileName = fileName.Trim('_');

            // Ensure not empty after sanitization
            if (string.IsNullOrEmpty(fileName))
                return "Unnamed";

            return fileName;
        }

        /// <summary>
        /// Get display string for UI
        /// </summary>
        public string GetDisplayString()
        {
            if (Tokens.Count == 0)
                return "[No naming rules defined]";

            var tokenNames = Tokens.OrderBy(t => t.Order)
                                  .Select(t => {
                                      var prefix = string.IsNullOrEmpty(t.Prefix) ? "" : $"{t.Prefix}";
                                      var suffix = string.IsNullOrEmpty(t.Suffix) ? "" : $"{t.Suffix}";
                                      return $"{prefix}{{{t.ParameterName}}}{suffix}";
                                  });

            return string.Join(Separator, tokenNames) + FileExtension;
        }

        public override string ToString()
        {
            return GetDisplayString();
        }
    }

    /// <summary>
    /// Represents a single parameter token in the naming rule
    /// </summary>
    public class NamingToken
    {
        /// <summary>
        /// Parameter name to extract from sheet
        /// </summary>
        public string ParameterName { get; set; }

        /// <summary>
        /// Text to add before the parameter value
        /// </summary>
        public string Prefix { get; set; }

        /// <summary>
        /// Text to add after the parameter value
        /// </summary>
        public string Suffix { get; set; }

        /// <summary>
        /// Order in the filename (0-based)
        /// </summary>
        public int Order { get; set; }

        /// <summary>
        /// Sample value for preview (optional)
        /// </summary>
        public string SampleValue { get; set; }

        public NamingToken()
        {
            ParameterName = string.Empty;
            Prefix = string.Empty;
            Suffix = string.Empty;
            Order = 0;
            SampleValue = string.Empty;
        }

        public override string ToString()
        {
            return $"{Prefix}{{{ParameterName}}}{Suffix}";
        }
    }
}