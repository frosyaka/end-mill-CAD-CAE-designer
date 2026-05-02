namespace WindowsFormsApp1.Domain
{
    public sealed class CutterBuildResult
    {
        public CutterBuildResult(string[] bodyNames)
        {
            BodyNames = bodyNames;
        }

        public string[] BodyNames { get; }
    }
}
