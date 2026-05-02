using System;
using System.Runtime.InteropServices;
using CosmosWorksLib;
using SolidWorks.Interop.sldworks;
using WindowsFormsApp1.Domain;

namespace WindowsFormsApp1.SolidWorks
{
    internal sealed class FrequencyAnalyzer
    {
        private const double MillimetersPerMeter = 1000d;
        private const string CosmosWorksProgId = "CosmosWorks.CosmosWorks";
        private const string StudyName = "Частота 1";
        private const string MaterialLibraryName = "solidworks materials";
        private const string MaterialName = "Простая углеродистая сталь";

        private readonly ISolidWorksDocumentProvider documentProvider;

        public FrequencyAnalyzer(ISolidWorksDocumentProvider documentProvider)
        {
            this.documentProvider = documentProvider ?? throw new ArgumentNullException(nameof(documentProvider));
        }

        public OperationResult Run(AnalysisParameters parameters, string[] bodyNames)
        {
            if (parameters == null)
            {
                return OperationResult.Fail("Параметры анализа не заданы.");
            }

            if (bodyNames == null || bodyNames.Length == 0)
            {
                return OperationResult.Fail("Не найдены тела модели для анализа.");
            }

            try
            {
                return RunInternal(parameters, bodyNames);
            }
            catch (Exception ex)
            {
                return OperationResult.Fail($"Ошибка частотного анализа: {ex.Message}");
            }
        }

        private OperationResult RunInternal(AnalysisParameters parameters, string[] bodyNames)
        {
            double radius = parameters.Diameter / MillimetersPerMeter / 2;
            double length = parameters.Length / MillimetersPerMeter;
            double meshSize = parameters.MeshSize / MillimetersPerMeter;
            double meshAllowance = parameters.MeshAllowance / MillimetersPerMeter;

            OperationResult<ModelDoc2> modelResult = documentProvider.GetActiveModelDocument();
            if (!modelResult.IsSuccess)
            {
                return OperationResult.Fail(modelResult.ErrorMessage);
            }

            ModelDoc2 model = modelResult.Value;

            dynamic cosmosWorksAddIn = GetCosmosWorksAddIn(model);
            if (cosmosWorksAddIn == null)
            {
                return OperationResult.Fail("CosmosWorks Add-in не загружен. Убедитесь, что SolidWorks Simulation активирован.");
            }

            dynamic cosmosWorks = cosmosWorksAddIn.CosmosWorks;
            if (cosmosWorks == null)
            {
                return OperationResult.Fail("Не удалось получить интерфейс CosmosWorks.");
            }

            CWModelDoc activeDocument = cosmosWorks.ActiveDoc;
            CWStudyManager studyManager = activeDocument.StudyManager;
            studyManager.ActiveStudy = 0;

            CWStudy newStudy = studyManager.CreateNewStudy3(StudyName, 1, -1, out int errorCode);
            if (newStudy == null && errorCode != 0)
            {
                return OperationResult.Fail($"Не удалось создать исследование SolidWorks Simulation. Код ошибки: {errorCode}.");
            }

            CWStudy study = studyManager.GetStudy(0);
            if (study == null)
            {
                return OperationResult.Fail("Не удалось получить созданное исследование SolidWorks Simulation.");
            }

            ApplyMaterial(model, study, bodyNames, ref errorCode);
            AddFixedRestraint(model, study, radius, length, ref errorCode);

            model.GraphicsRedraw2();

            errorCode = study.CreateMesh(2, meshSize, meshAllowance);
            if (errorCode != 0)
            {
                return OperationResult.Fail($"Не удалось создать сетку для анализа. Код ошибки: {errorCode}.");
            }

            errorCode = study.RunAnalysis();
            if (errorCode != 0)
            {
                return OperationResult.Fail($"Не удалось выполнить частотный анализ. Код ошибки: {errorCode}.");
            }

            model.GraphicsRedraw2();
            return OperationResult.Success();
        }

        private static dynamic GetCosmosWorksAddIn(ModelDoc2 model)
        {
            if (model == null)
            {
                return null;
            }

            ISldWorks solidWorks = (ISldWorks)Marshal.GetActiveObject("SldWorks.Application");
            return solidWorks.GetAddInObject(CosmosWorksProgId);
        }

        private static void ApplyMaterial(ModelDoc2 model, CWStudy study, string[] bodyNames, ref int errorCode)
        {
            CWSolidManager solidManager = study.SolidManager;

            foreach (string bodyName in bodyNames)
            {
                if (string.IsNullOrWhiteSpace(bodyName))
                {
                    continue;
                }

                model.Extension.SelectByID2(bodyName, "SOLIDBODY", 0, 0, 0, true, 0, null, 0);
                errorCode = solidManager.SetLibraryMaterialToSelectedEntities(MaterialLibraryName, MaterialName);
                model.ClearSelection2(true);
            }
        }

        private static void AddFixedRestraint(ModelDoc2 model, CWStudy study, double radius, double length, ref int errorCode)
        {
            model.Extension.SelectByRay(radius, length + 0.001, 0, -1, 0, 0, 0.00001, 2, true, 0, 0);
            CWLoadsAndRestraintsManager loadsManager = study.LoadsAndRestraintsManager;
            object selectedObject = model.SelectionManager.GetSelectedObject6(1, -1);
            object[] selectedObjects = new object[] { selectedObject };
            loadsManager.AddRestraint(0, selectedObjects, null, out errorCode);
            model.ClearSelection2(true);
        }
    }
}
