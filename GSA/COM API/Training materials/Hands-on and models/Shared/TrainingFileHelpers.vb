Imports System.IO

Module TrainingFileHelpers
    Public Function CreateWorkingDirectory() As String
        Dim folder As String = Path.Combine(Path.GetTempPath(), "GSA-API-Training", Guid.NewGuid().ToString())
        Directory.CreateDirectory(folder)
        Console.WriteLine("Working directory: " & folder)
        Return folder
    End Function

    Public Function CopyModel(name As String, folder As String) As String
        Dim source As String = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models", name)
        Dim destination As String = Path.Combine(folder, name)
        File.Copy(source, destination)
        Return destination
    End Function
End Module
