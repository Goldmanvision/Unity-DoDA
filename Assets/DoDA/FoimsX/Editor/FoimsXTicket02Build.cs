using UnityEditor;

namespace DoDA.FoimsX.EditorTools
{
    /// <summary>Ticket 02 only: menu entry that builds Assets/Scenes/TestRoom.unity as a Windows x64 Mono player.</summary>
    /// <remarks>It does not change EditorBuildSettings, SampleScene or any project setting. The work is done by FoimsXTicketBuild.Run.</remarks>
    public static class FoimsXTicket02Build
    {
        private const string Tag = "T02BUILD";
        private const string OutRoot = @"E:\Dev\Unity-DoDA-builds\ticket02";
        private const string ExeName = "Unity-DoDA-Ticket02.exe";

        /// <summary>Menu entry: builds with the Ticket 02 output folder and exe name.</summary>
        [MenuItem("DoDA/Build Ticket 02 Windows x64 Mono")]
        public static void Build()
        {
            FoimsXTicketBuild.Run(Tag, OutRoot, ExeName);
        }
    }
}
