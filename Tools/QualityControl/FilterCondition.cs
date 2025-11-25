using System;
using System.Collections.Generic;
using RevitDB = Autodesk.Revit.DB;

namespace BWERevitPlugin.Tools.QualityControl
{
    /// <summary>
    /// Represents a single filter condition for smart isolation
    /// </summary>
    public class FilterCondition
    {
        public RevitDB.BuiltInCategory Category { get; set; }
        public string ParameterName { get; set; }
        public RevitDB.StorageType ParameterStorageType { get; set; }
        public ComparisonOperator Operator { get; set; }
        public string Value { get; set; }
        public LogicalOperator LogicalOperator { get; set; } = LogicalOperator.And;
        public bool IsTypeParameter { get; set; }

        public FilterCondition()
        {
            Category = RevitDB.BuiltInCategory.OST_Walls;
            ParameterName = "";
            Value = "";
            Operator = ComparisonOperator.Equals;
        }

        public override string ToString()
        {
            var logicalOp = LogicalOperator == LogicalOperator.And ? "AND" : "OR";
            return $"{logicalOp} {Category} - {ParameterName} {Operator} '{Value}'";
        }
    }

    /// <summary>
    /// Available comparison operators
    /// </summary>
    public enum ComparisonOperator
    {
        // String operations
        Equals,
        NotEquals,
        Contains,
        NotContains,
        StartsWith,
        EndsWith,

        // Numeric operations
        GreaterThan,
        LessThan,
        GreaterOrEqual,
        LessOrEqual,

        // Special operations
        IsEmpty,
        IsNotEmpty
    }

    /// <summary>
    /// Logical operators for combining conditions
    /// </summary>
    public enum LogicalOperator
    {
        And,
        Or
    }

    /// <summary>
    /// Helper class for UI display
    /// </summary>
    public static class OperatorHelper
    {
        public static readonly Dictionary<ComparisonOperator, string> OperatorDisplayNames =
            new Dictionary<ComparisonOperator, string>
            {
                { ComparisonOperator.Equals, "Equals" },
                { ComparisonOperator.NotEquals, "Not Equals" },
                { ComparisonOperator.Contains, "Contains" },
                { ComparisonOperator.NotContains, "Does Not Contain" },
                { ComparisonOperator.StartsWith, "Starts With" },
                { ComparisonOperator.EndsWith, "Ends With" },
                { ComparisonOperator.GreaterThan, "Greater Than" },
                { ComparisonOperator.LessThan, "Less Than" },
                { ComparisonOperator.GreaterOrEqual, "Greater or Equal" },
                { ComparisonOperator.LessOrEqual, "Less or Equal" },
                { ComparisonOperator.IsEmpty, "Is Empty" },
                { ComparisonOperator.IsNotEmpty, "Is Not Empty" }
            };

        public static ComparisonOperator[] GetOperatorsForStorageType(RevitDB.StorageType storageType)
        {
            switch (storageType)
            {
                case RevitDB.StorageType.String:
                    return new[]
                    {
                        ComparisonOperator.Equals, ComparisonOperator.NotEquals,
                        ComparisonOperator.Contains, ComparisonOperator.NotContains,
                        ComparisonOperator.StartsWith, ComparisonOperator.EndsWith,
                        ComparisonOperator.IsEmpty, ComparisonOperator.IsNotEmpty
                    };

                case RevitDB.StorageType.Integer:
                case RevitDB.StorageType.Double:
                    return new[]
                    {
                        ComparisonOperator.Equals, ComparisonOperator.NotEquals,
                        ComparisonOperator.GreaterThan, ComparisonOperator.LessThan,
                        ComparisonOperator.GreaterOrEqual, ComparisonOperator.LessOrEqual
                    };

                case RevitDB.StorageType.ElementId:
                    return new[]
                    {
                        ComparisonOperator.Equals, ComparisonOperator.NotEquals
                    };

                default:
                    return new[]
                    {
                        ComparisonOperator.Equals, ComparisonOperator.NotEquals
                    };
            }
        }
    }
}