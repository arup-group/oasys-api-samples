Imports Interop.Gsa_10_3

Module Module1

    Sub Main()
        Dim workingDirectory As String = CreateWorkingDirectory()
        Dim gsa As New Interop.Gsa_10_3.ComAuto

        Try
            gsa.NewFile()

            Dim tol As Double = 0.000001

            ' generate nodes here
            Dim n1 As Integer = gsa.Gen_NodeAt(0, 0, 0, tol)
            Dim n2 As Integer = gsa.Gen_NodeAt(0, 0, 5, tol)
            Dim n3 As Integer = gsa.Gen_NodeAt(0, 5, 5, tol)
            Dim n4 As Integer = gsa.Gen_NodeAt(0, 5, 0, tol)

            ' generate elements between them
            ' EL,1,,NO_RGB,BEAM,1,1,1,2
            ' EL.2 | num | name | colour | type | prop | group | topo() | orient_node | orient_angle |
            ' is_rls { | rls { | k } } is_offset { | ox | oy | oz } | dummy

            Dim ret As Integer ' to store the return code
            Dim gwaRecord As String ' to construct the GWA string
            Dim elRef As Integer ' to store element number


            Dim outputPath As String = System.IO.Path.Combine(workingDirectory, "portalframe01.gwb")
            If gsa.SaveAs(outputPath) <> 0 Then
                Throw New InvalidOperationException("Failed to save model: " & outputPath)
            End If
            Console.WriteLine("Saved model: " & outputPath)
        Finally
            gsa.Close()
        End Try

    End Sub

End Module
