using System;
using WindowsFormsApp1.Domain;
using WindowsFormsApp1.Infrastructure;
using WindowsFormsApp1.SolidWorks;

namespace WindowsFormsApp1.UI
{
    internal sealed class BuilderFormController
    {
        private readonly ModelBuilder modelBuilder;
        private readonly FrequencyAnalyzer frequencyAnalyzer;
        private readonly SolidWorksModelSaver modelSaver;

        public BuilderFormController()
        {
            AppSettings settings = new AppSettings();
            ISolidWorksDocumentProvider documentProvider = new SolidWorksDocumentProvider();

            modelBuilder = new ModelBuilder(documentProvider);
            frequencyAnalyzer = new FrequencyAnalyzer(documentProvider);
            modelSaver = new SolidWorksModelSaver(documentProvider, settings);
        }

        public OperationResult BuildAndAnalyze(CutterParameters cutterParameters, AnalysisParameters analysisParameters)
        {
            OperationResult<CutterBuildResult> buildResult = modelBuilder.Build(cutterParameters);
            if (!buildResult.IsSuccess)
            {
                return OperationResult.Fail(buildResult.ErrorMessage);
            }

            return frequencyAnalyzer.Run(analysisParameters, buildResult.Value.BodyNames);
        }

        public OperationResult SaveModel(string fileNameWithoutExtension)
        {
            return modelSaver.SaveActiveModel(fileNameWithoutExtension);
        }
    }
}
