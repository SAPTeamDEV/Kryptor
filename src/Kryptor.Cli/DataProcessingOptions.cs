namespace SAPTeam.Kryptor.Cli
{
    public class DataProcessingOptions
    {
        public int BlockSize { get; set; }
        public string Provider { get; set; }
        public string[] Parameters { get; set; }
        public bool Continuous { get; set; }
        public bool RemoveHash { get; set; }
        public bool DynamicBlockProcessing { get; set; }
        public string OutputPath { get; set; }
        public string KeyStore { get; set; }
        public string[] Files { get; set; }
    }
}