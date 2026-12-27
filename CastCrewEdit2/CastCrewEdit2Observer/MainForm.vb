Imports System.IO
Imports System.Windows.Forms
Imports DoenaSoft.DVDProfiler.CastCrewEdit2

Public Class MainForm

    Private CastCrewEditManager As CastCrewEditManager = Nothing

    Private Sub HandleFormLoad(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim path As String = My.Settings.Default.CastCrewEditPath

        If File.Exists(path) Then
            Me.CastCrewEditExe.Text = path
        End If

        Me.LanguageComboBox.SelectedIndex = 0
        Me.BrowserComboBox.SelectedIndex = 1
    End Sub

    Private Sub HandleFormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        If (CastCrewEditManager IsNot Nothing) Then
            RemoveHandler CastCrewEditManager.CastCompleted, AddressOf Me.HandleCastCompleted
            RemoveHandler CastCrewEditManager.CrewCompleted, AddressOf Me.HandleCrewCompleted

            CastCrewEditManager.Dispose()

            CastCrewEditManager = Nothing
        End If

        My.Settings.Default.CastCrewEditPath = Me.CastCrewEditExe.Text
        My.Settings.Default.Save()
    End Sub

    Private Sub HandleStartCastCrewButtonClick(sender As Object, e As EventArgs) Handles StartCastCrewButton.Click
        If String.IsNullOrWhiteSpace(Me.CastCrewEditExe.Text) OrElse Not File.Exists(Me.CastCrewEditExe.Text) Then
            MessageBox.Show("Cast/Crew Edit 2 does not exist in selected location", String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error)

            Exit Sub
        End If
        If (CastCrewEditManager Is Nothing AndAlso Me.CastCrewEditExe.Text <> String.Empty) Then
            Dim exe As New FileInfo(Me.CastCrewEditExe.Text)

            If exe.Exists Then
                Try
                    CastCrewEditManager = New CastCrewEditManager(exe)

                    AddHandler CastCrewEditManager.CastCompleted, AddressOf Me.HandleCastCompleted
                    AddHandler CastCrewEditManager.CrewCompleted, AddressOf Me.HandleCrewCompleted
                Catch ex As ApplicationException
                    MessageBox.Show(ex.Message, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error)

                    Exit Sub
                Catch ex As Exception
                    MessageBox.Show("Could not properly start Cast/Crew Edit 2" + Environment.NewLine + ex.Message, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error)

                    Exit Sub
                End Try
            End If
        End If

        Try
            CastCrewEditManager.Run(Me.LanguageComboBox.Text, Me.BrowserComboBox.Text)
        Catch ex As Exception
            MessageBox.Show(ex.Message, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub HandleCrewCompleted(sender As Object, e As XmlEventArgs)
        MessageBox.Show(e.Xml)

        If (CastCrewEditManager IsNot Nothing) Then
            CastCrewEditManager.Kill()
        End If
    End Sub

    Private Sub HandleCastCompleted(sender As Object, e As XmlEventArgs)
        MessageBox.Show(e.Xml)
    End Sub
End Class
