using System;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using WindowsFormsApp1.Domain;

namespace WindowsFormsApp1.SolidWorks
{
    public sealed class SolidWorksDocumentProvider : ISolidWorksDocumentProvider
    {
        private const string SolidWorksApplicationProgId = "SldWorks.Application";

        public OperationResult<ModelDoc2> GetActiveModelDocument()
        {
            try
            {
                ISldWorks solidWorks = (ISldWorks)Marshal.GetActiveObject(SolidWorksApplicationProgId);
                if (solidWorks == null)
                {
                    return OperationResult<ModelDoc2>.Fail("SolidWorks не запущен.");
                }

                ModelDoc2 model = (ModelDoc2)solidWorks.ActiveDoc;
                if (model == null)
                {
                    return OperationResult<ModelDoc2>.Fail("В SolidWorks нет активного документа детали.");
                }

                return OperationResult<ModelDoc2>.Success(model);
            }
            catch (COMException)
            {
                return OperationResult<ModelDoc2>.Fail("SolidWorks не запущен или недоступен через COM.");
            }
            catch (Exception ex)
            {
                return OperationResult<ModelDoc2>.Fail($"Ошибка подключения к SolidWorks: {ex.Message}");
            }
        }
    }
}
