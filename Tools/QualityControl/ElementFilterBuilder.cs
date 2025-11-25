using System;
using System.Collections.Generic;
using System.Linq;
using RevitDB = Autodesk.Revit.DB;

namespace BWERevitPlugin.Tools.QualityControl
{
    /// <summary>
    /// Builds and executes Revit element filters based on conditions
    /// </summary>
    public class ElementFilterBuilder
    {
        private readonly RevitDB.Document _doc;

        public ElementFilterBuilder(RevitDB.Document doc)
        {
            _doc = doc ?? throw new ArgumentNullException(nameof(doc));
        }

        /// <summary>
        /// Get all available model categories in the document
        /// </summary>
        public List<RevitDB.BuiltInCategory> GetModelCategories()
        {
            var categories = new List<RevitDB.BuiltInCategory>();

            // Common model categories - extend this list as needed
            var commonCategories = new[]
            {
                RevitDB.BuiltInCategory.OST_Walls,
                RevitDB.BuiltInCategory.OST_Doors,
                RevitDB.BuiltInCategory.OST_Windows,
                RevitDB.BuiltInCategory.OST_Floors,
                RevitDB.BuiltInCategory.OST_Roofs,
                RevitDB.BuiltInCategory.OST_Ceilings,
                RevitDB.BuiltInCategory.OST_Columns,
                RevitDB.BuiltInCategory.OST_StructuralFraming,
                RevitDB.BuiltInCategory.OST_StructuralColumns,
                RevitDB.BuiltInCategory.OST_StructuralFoundation,
                RevitDB.BuiltInCategory.OST_Stairs,
                RevitDB.BuiltInCategory.OST_Ramps,
                RevitDB.BuiltInCategory.OST_Railings,
                RevitDB.BuiltInCategory.OST_Furniture,
                RevitDB.BuiltInCategory.OST_FurnitureSystems,
                RevitDB.BuiltInCategory.OST_SpecialityEquipment,
                RevitDB.BuiltInCategory.OST_ElectricalFixtures,
                RevitDB.BuiltInCategory.OST_LightingFixtures,
                RevitDB.BuiltInCategory.OST_PlumbingFixtures,
                RevitDB.BuiltInCategory.OST_MechanicalEquipment,
                RevitDB.BuiltInCategory.OST_ElectricalEquipment,
                RevitDB.BuiltInCategory.OST_Casework,
                RevitDB.BuiltInCategory.OST_GenericModel,
                RevitDB.BuiltInCategory.OST_Mass,
                RevitDB.BuiltInCategory.OST_CurtainWallPanels,
                RevitDB.BuiltInCategory.OST_CurtainWallMullions
            };

            foreach (var category in commonCategories)
            {
                // Check if category has elements in current view
                var collector = new RevitDB.FilteredElementCollector(_doc, _doc.ActiveView.Id)
                    .OfCategory(category)
                    .WhereElementIsNotElementType();

                if (collector.Any())
                {
                    categories.Add(category);
                }
            }

            return categories.OrderBy(c => GetCategoryDisplayName(c)).ToList();
        }

        /// <summary>
        /// Get available parameters for a specific category
        /// </summary>
        public List<ParameterInfo> GetParametersForCategory(RevitDB.BuiltInCategory category)
        {
            var parameters = new Dictionary<string, ParameterInfo>();

            var collector = new RevitDB.FilteredElementCollector(_doc, _doc.ActiveView.Id)
                .OfCategory(category)
                .WhereElementIsNotElementType();

            // Sample first 50 elements to find common parameters
            foreach (RevitDB.Element elem in collector.Take(50))
            {
                // Instance parameters
                foreach (RevitDB.Parameter param in elem.Parameters)
                {
                    if (param.Definition != null && !string.IsNullOrEmpty(param.Definition.Name))
                    {
                        var key = $"Instance_{param.Definition.Name}";
                        if (!parameters.ContainsKey(key))
                        {
                            parameters[key] = new ParameterInfo
                            {
                                Name = param.Definition.Name,
                                StorageType = param.StorageType,
                                IsTypeParameter = false
                            };
                        }
                    }
                }

                // Type parameters
                if (elem.GetTypeId() != RevitDB.ElementId.InvalidElementId)
                {
                    var elemType = _doc.GetElement(elem.GetTypeId());
                    if (elemType != null)
                    {
                        foreach (RevitDB.Parameter param in elemType.Parameters)
                        {
                            if (param.Definition != null && !string.IsNullOrEmpty(param.Definition.Name))
                            {
                                var key = $"Type_{param.Definition.Name}";
                                if (!parameters.ContainsKey(key))
                                {
                                    parameters[key] = new ParameterInfo
                                    {
                                        Name = param.Definition.Name,
                                        StorageType = param.StorageType,
                                        IsTypeParameter = true
                                    };
                                }
                            }
                        }
                    }
                }
            }

            return parameters.Values
                .OrderBy(p => p.IsTypeParameter ? 1 : 0)
                .ThenBy(p => p.Name)
                .ToList();
        }

        /// <summary>
        /// Execute filter conditions and return matching elements
        /// </summary>
        public List<RevitDB.ElementId> ExecuteFilter(List<FilterCondition> conditions)
        {
            if (!conditions.Any())
                return new List<RevitDB.ElementId>();

            var results = new List<RevitDB.ElementId>();

            // Group conditions by category for efficient filtering
            var conditionsByCategory = conditions.GroupBy(c => c.Category);

            foreach (var categoryGroup in conditionsByCategory)
            {
                var categoryResults = FilterByCategory(categoryGroup.Key, categoryGroup.ToList());
                results.AddRange(categoryResults);
            }

            return results.Distinct().ToList();
        }

        /// <summary>
        /// Preview count of elements that would match the conditions
        /// </summary>
        public int PreviewElementCount(List<FilterCondition> conditions)
        {
            return ExecuteFilter(conditions).Count;
        }

        private List<RevitDB.ElementId> FilterByCategory(RevitDB.BuiltInCategory category, List<FilterCondition> conditions)
        {
            var collector = new RevitDB.FilteredElementCollector(_doc, _doc.ActiveView.Id)
                .OfCategory(category)
                .WhereElementIsNotElementType();

            var matchingElements = new List<RevitDB.ElementId>();

            foreach (RevitDB.Element element in collector)
            {
                if (ElementMatchesConditions(element, conditions))
                {
                    matchingElements.Add(element.Id);
                }
            }

            return matchingElements;
        }

        private bool ElementMatchesConditions(RevitDB.Element element, List<FilterCondition> conditions)
        {
            if (!conditions.Any()) return true;

            // Start with the first condition
            bool result = EvaluateCondition(element, conditions.First());

            // Process remaining conditions with their logical operators
            for (int i = 1; i < conditions.Count; i++)
            {
                var condition = conditions[i];
                bool conditionResult = EvaluateCondition(element, condition);

                switch (condition.LogicalOperator)
                {
                    case LogicalOperator.And:
                        result = result && conditionResult;
                        break;
                    case LogicalOperator.Or:
                        result = result || conditionResult;
                        break;
                }
            }

            return result;
        }

        private bool EvaluateCondition(RevitDB.Element element, FilterCondition condition)
        {
            try
            {
                RevitDB.Parameter parameter = GetParameter(element, condition.ParameterName, condition.IsTypeParameter);
                if (parameter == null) return false;

                return EvaluateParameterCondition(parameter, condition);
            }
            catch
            {
                return false;
            }
        }

        private RevitDB.Parameter GetParameter(RevitDB.Element element, string parameterName, bool isTypeParameter)
        {
            if (isTypeParameter)
            {
                var elementType = _doc.GetElement(element.GetTypeId());
                return elementType?.LookupParameter(parameterName);
            }
            else
            {
                return element.LookupParameter(parameterName);
            }
        }

        private bool EvaluateParameterCondition(RevitDB.Parameter parameter, FilterCondition condition)
        {
            if (!parameter.HasValue && condition.Operator != ComparisonOperator.IsEmpty)
                return condition.Operator == ComparisonOperator.IsNotEmpty ? false : true;

            switch (condition.Operator)
            {
                case ComparisonOperator.IsEmpty:
                    return !parameter.HasValue || string.IsNullOrEmpty(parameter.AsValueString());

                case ComparisonOperator.IsNotEmpty:
                    return parameter.HasValue && !string.IsNullOrEmpty(parameter.AsValueString());
            }

            switch (parameter.StorageType)
            {
                case RevitDB.StorageType.String:
                    return EvaluateStringCondition(parameter.AsString(), condition);

                case RevitDB.StorageType.Integer:
                    return EvaluateNumericCondition(parameter.AsInteger(), condition);

                case RevitDB.StorageType.Double:
                    return EvaluateNumericCondition(parameter.AsDouble(), condition);

                case RevitDB.StorageType.ElementId:
                    return EvaluateElementIdCondition(parameter.AsElementId(), condition);

                default:
                    return false;
            }
        }

        private bool EvaluateStringCondition(string value, FilterCondition condition)
        {
            if (value == null) value = "";
            var conditionValue = condition.Value ?? "";

            switch (condition.Operator)
            {
                case ComparisonOperator.Equals:
                    return value.Equals(conditionValue, StringComparison.OrdinalIgnoreCase);
                case ComparisonOperator.NotEquals:
                    return !value.Equals(conditionValue, StringComparison.OrdinalIgnoreCase);
                case ComparisonOperator.Contains:
                    return value.IndexOf(conditionValue, StringComparison.OrdinalIgnoreCase) >= 0;
                case ComparisonOperator.NotContains:
                    return value.IndexOf(conditionValue, StringComparison.OrdinalIgnoreCase) < 0;
                case ComparisonOperator.StartsWith:
                    return value.StartsWith(conditionValue, StringComparison.OrdinalIgnoreCase);
                case ComparisonOperator.EndsWith:
                    return value.EndsWith(conditionValue, StringComparison.OrdinalIgnoreCase);
                default:
                    return false;
            }
        }

        private bool EvaluateNumericCondition(double value, FilterCondition condition)
        {
            if (!double.TryParse(condition.Value, out double conditionValue))
                return false;

            switch (condition.Operator)
            {
                case ComparisonOperator.Equals:
                    return Math.Abs(value - conditionValue) < 1e-9;
                case ComparisonOperator.NotEquals:
                    return Math.Abs(value - conditionValue) >= 1e-9;
                case ComparisonOperator.GreaterThan:
                    return value > conditionValue;
                case ComparisonOperator.LessThan:
                    return value < conditionValue;
                case ComparisonOperator.GreaterOrEqual:
                    return value >= conditionValue;
                case ComparisonOperator.LessOrEqual:
                    return value <= conditionValue;
                default:
                    return false;
            }
        }

        private bool EvaluateElementIdCondition(RevitDB.ElementId value, FilterCondition condition)
        {
            if (!int.TryParse(condition.Value, out int conditionId))
                return false;

            var conditionElementId = RevitDB.ElementId.InvalidElementId;

            // Try to create ElementId from the integer value
            try
            {
                // In Revit 2024, use Value property instead of IntegerValue
                switch (condition.Operator)
                {
                    case ComparisonOperator.Equals:
                        return value.Value == conditionId;
                    case ComparisonOperator.NotEquals:
                        return value.Value != conditionId;
                    default:
                        return false;
                }
            }
            catch
            {
                return false;
            }
        }

        public string GetCategoryDisplayName(RevitDB.BuiltInCategory category)
        {
            try
            {
                var cat = RevitDB.Category.GetCategory(_doc, category);
                return cat?.Name ?? category.ToString().Replace("OST_", "");
            }
            catch
            {
                return category.ToString().Replace("OST_", "");
            }
        }
    }

    /// <summary>
    /// Helper class for parameter information
    /// </summary>
    public class ParameterInfo
    {
        public string Name { get; set; }
        public RevitDB.StorageType StorageType { get; set; }
        public bool IsTypeParameter { get; set; }

        public string DisplayName => IsTypeParameter ? $"[Type] {Name}" : Name;
    }
}