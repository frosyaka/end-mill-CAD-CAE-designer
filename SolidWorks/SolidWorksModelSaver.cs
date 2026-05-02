using System;
using System.IO;
using SolidWorks.Interop.sldworks;
using WindowsFormsApp1.Domain;
using WindowsFormsApp1.Infrastructure;

namespace WindowsFormsApp1.SolidWorks
{
    public sealed class SolidWorksModelSaver
    {
        private const string SolidWorksPartExtension = ".SLDPRT";
        private readonly ISolidWorksDocumentProvider documentProvider;
        private readonly AppSettings settings;

        public SolidWorksModelSaver(ISolidWorksDocumentProvider documentProvider, AppSettings settings)
        {
            this.documentProvider = documentProvider ?? throw new ArgumentNullException(nameof(documentProvider));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public OperationResult SaveActiveModel(string fileNameWithoutExtension)
        {
            if (string.IsNullOrWhiteSpace(fileNameWithoutExtension))
            {
                return OperationResult.Fail("Введите имя файла для сохранения.");
            }

            string safeFileName = MakeSafeFileName(fileNameWithoutExtension.Trim());
            string saveDirectory = settings.GetSaveDirectory();
            Directory.CreateDirectory(saveDirectory);

            OperationResult<ModelDoc2> modelResult = documentProvider.GetActiveModelDocument();
            if (!modelResult.IsSuccess)
            {
                return OperationResult.Fail(modelResult.ErrorMessage);
            }

            string fullPath = Path.Combine(saveDirectory, safeFileName + SolidWorksPartExtension);
            modelResult.Value.SaveAs(fullPath);
            return OperationResult.Success();
        }

        private static string MakeSafeFileName(string fileName)
        {
            foreach (char invalidChar in Path.GetInvalidFileNameChars())
            {
                fileName = fileName.Replace(invalidChar, '_');
            }

            return fileName;
        }
    }
}
