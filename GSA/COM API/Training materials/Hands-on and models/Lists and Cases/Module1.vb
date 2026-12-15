Imports Interop.Gsa_10_3
Imports System.Diagnostics

Module Module1

    Sub Main()
        Dim workingDirectory As String = CreateWorkingDirectory()
        Dim modelPath As String = CopyModel("portalframe02.gwb", workingDirectory)
        Dim gsa As New Interop.Gsa_10_3.ComAuto

        Try
            ' open existing file
            If gsa.Open(modelPath) <> 0 Then
                Throw New InvalidOperationException("Failed to open model: " & modelPath)
            End If

            Dim ents() As Integer = Nothing ' array to store node numbers in the list

            'add code here

            If ents Is Nothing Then
                Throw New InvalidOperationException("Complete the EntitiesInList exercise before running this sample.")
            End If

            ' loop over the contents of the list
            For Each ent In ents
                ' fetch node as a GWA string
                Dim gwa As String = gsa.GwaCommand("GET, NODE," & ent)
                ' write it to the console
                Console.WriteLine(gwa)
                ' Fix all nodes
                gwa += ",NO_GRID,0,REST,1,1,1,1,1,1"
                ' store back into GSA
                gsa.GwaCommand(gwa)
            Next

            Dim outputPath As String = System.IO.Path.Combine(workingDirectory, "portalframe03.gwb")
            If gsa.SaveAs(outputPath) <> 0 Then
                Throw New InvalidOperationException("Failed to save model: " & outputPath)
            End If
            Console.WriteLine("Saved model: " & outputPath)
        Finally
            gsa.Close()
        End Try

    End Sub

End Module
