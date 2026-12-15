Imports Interop.Gsa_10_3
Imports System.Diagnostics

Module Module1

    Sub Main()


        Dim workingDirectory As String = CreateWorkingDirectory()
        Dim modelPath As String = CopyModel("portalframe04.gwb", workingDirectory)
        Dim gsa As New Interop.Gsa_10_3.ComAuto

        Try
            ' open existing file
            If gsa.Open(modelPath) <> 0 Then
                Throw New InvalidOperationException("Failed to open model: " & modelPath)
            End If
            gsa.Analyse()

            Dim ret As Integer

            ' Assume we're interested in windloads (L2)
            Dim analysiscase As Integer = 2
            Dim acaseString As String = "A" & analysiscase

            ret = gsa.CaseExist("A", analysiscase)

            If 0 = ret Then
                Console.WriteLine("Analysis case {0} does not exist. ", analysiscase)
                Exit Sub
            End If

            ret = gsa.CaseResultsExist("A", analysiscase, 0)
            If 0 = ret Then
                Console.WriteLine("No results for case A" & analysiscase)
                Exit Sub
            End If

            ' Lets look at reactions in X
            Dim dataref As Integer = 12004002
            Dim OP_INIT_INFINITY As Integer = &H40
            Dim OP_IS_PER_REC As Integer = &H2


            Dim outputPath As String = System.IO.Path.Combine(workingDirectory, "portalframe05.gwb")
            If gsa.SaveAs(outputPath) <> 0 Then
                Throw New InvalidOperationException("Failed to save model: " & outputPath)
            End If
            Console.WriteLine("Saved model: " & outputPath)
        Finally
            gsa.Close()
        End Try

    End Sub

End Module
