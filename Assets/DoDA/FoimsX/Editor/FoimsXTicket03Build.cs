using UnityEditor;

namespace DoDA.FoimsX.EditorTools
{
    /// <summary>Ticket 03 only: menu entry that builds Assets/Scenes/TestRoom.unity as a Windows x64 Mono player.</summary>
    /// <remarks>It does not change EditorBuildSettings, SampleScene or any project setting. The work is done by FoimsXTicketBuild.Run.</remarks>
    public static class FoimsXTicket03Build
    {
        private const string Tag = "T03BUILD";
        private const string OutRoot = @"E:\Dev\Unity-DoDA-builds\ticket03";
        private const string ExeName = "Unity-DoDA-Ticket03.exe";

        /// <summary>Menu entry: builds with the Ticket 03 output folder and exe name.</summary>
        [MenuItem("DoDA/Build Ticket 03 Windows x64 Mono")]
        public static void Build()
        {
            FoimsXTicketBuild.Run(Tag, OutRoot, ExeName);
        }
    }
}
