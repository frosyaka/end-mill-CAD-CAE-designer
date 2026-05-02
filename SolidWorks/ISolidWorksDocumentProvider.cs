using SolidWorks.Interop.sldworks;
using WindowsFormsApp1.Domain;

namespace WindowsFormsApp1.SolidWorks
{
    public interface ISolidWorksDocumentProvider
    {
        OperationResult<ModelDoc2> GetActiveModelDocument();
    }
}
