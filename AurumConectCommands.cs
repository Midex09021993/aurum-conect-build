using System;
using System.IO;
using Rhino;
using Rhino.FileIO;

namespace AurumConect
{
    internal static class AurumConectTransfer
    {
        private static AurumConectLocalServer _activeTransfer;

        internal static void SendActiveDocument()
        {
            RhinoDoc doc = RhinoDoc.ActiveDoc;
            if (doc == null)
            {
                RhinoApp.WriteLine("AURUM CONECT: no hay un documento activo.");
                return;
            }

            string tempDirectory = Path.Combine(Path.GetTempPath(), "AURUM-LAB", "AURUM-CONECT");
            Directory.CreateDirectory(tempDirectory);
            string documentName = Path.GetFileNameWithoutExtension(doc.Name);
            if (String.IsNullOrWhiteSpace(documentName)) documentName = "diseno";
            foreach (char invalid in Path.GetInvalidFileNameChars()) documentName = documentName.Replace(invalid, '_');
            string fileName = documentName + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".3dm";
            string outputPath = Path.Combine(tempDirectory, fileName);

            try
            {
                using (var options = new FileWriteOptions())
                {
                    options.WriteSelectedObjectsOnly = false;
                    options.WriteGeometryOnly = false;
                    options.WriteUserData = true;
                    options.IncludeRenderMeshes = true;
                    options.IncludeBitmapTable = true;
                    options.IncludeHistory = true;
                    options.SuppressDialogBoxes = true;

                    if (!doc.Write3dmFile(outputPath, options) || !File.Exists(outputPath))
                        throw new InvalidOperationException("Rhino no pudo generar la copia completa del documento.");
                }

                if (_activeTransfer != null)
                {
                    _activeTransfer.Dispose();
                    _activeTransfer = null;
                }

                _activeTransfer = AurumConectLocalServer.Start(outputPath);
                _activeTransfer.Run();
                AurumConectRenderWindow.Open(_activeTransfer.CreateHandoffUrl());
            }
            catch (Exception exception)
            {
                try
                {
                    if (_activeTransfer != null) _activeTransfer.Dispose();
                }
                catch { }
                _activeTransfer = null;

                try
                {
                    if (File.Exists(outputPath)) File.Delete(outputPath);
                }
                catch (Exception cleanupException)
                {
                    RhinoApp.WriteLine("AURUM CONECT: no se pudo eliminar la copia temporal: {0}", cleanupException.Message);
                }

                RhinoApp.WriteLine("AURUM CONECT: no se pudo preparar la transferencia segura: {0}", exception.Message);
                return;
            }

            RhinoApp.WriteLine("AURUM CONECT: documento Rhino completo preparado para AURUM RENDER ({0}).", Path.GetFileName(outputPath));
        }
    }
}
