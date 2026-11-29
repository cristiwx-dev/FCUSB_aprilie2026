Imports System.Resources
Imports FlashcatUSB.FcDetectDevice
Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.JTAG
Imports FlashcatUSB.USB

Public Class FlashcatInterface
    Public Event PrintConsoleEvent(msg As String)
    Public Event SetStatusEvent(msg As String)
    Public Event SetProgressEvent(percent As Integer)
    Public Event ExecuteScript(script_lines() As String)
    Public Event DetectEvent_Connected(PRG_IF As MemoryDeviceUSB, block_size As Integer, access As FlashAccess)
    Public Event DetectEvent_Peripheral(PRG_IF As MemoryDeviceUSB, PERPH As FC_Peripheral)

    Public Property MEM_IF As MemoryInterface
    Public Property MyResourceManager As ResourceManager = Nothing
    Public Property MySettings As FlashcatSettings = Nothing
    Public Property MyDatabase As FlashDatabase
    Public Property ClosingTime As Boolean = False  'Set to True when application is closing down

    Private MyFcUsbDevices As New List(Of FlashcatHardware)

    Public NAND_LayoutTool As NAND_LAYOUT_TOOL

    Sub New()
        MEM_IF = New MemoryInterface(Me)
    End Sub

    Public ReadOnly Property Mode As DeviceMode
        Get
            Return MySettings.OPERATION_MODE
        End Get
    End Property


#Region "Events"

    Private Sub OnConnectedEvent_Connected(PRG_IF As MemoryDeviceUSB, block_size As Integer, access As FlashAccess)
        RaiseEvent DetectEvent_Connected(PRG_IF, block_size, access)
    End Sub

    Private Sub OnConnectedEvent_Peripheral(PRG_IF As MemoryDeviceUSB, PERPH As FC_Peripheral)
        RaiseEvent DetectEvent_Peripheral(PRG_IF, PERPH)
    End Sub

    Public Sub OnDeviceUpdateProgress(device As FCUSB_DEVICE, percent As Integer)
        RaiseEvent SetProgressEvent(percent)
    End Sub

    Private Sub JTAG_ScriptExecute(script_lines() As String)
        RaiseEvent ExecuteScript(script_lines)
    End Sub

    Private Sub JTAG_PrintConsole(msg As String)
        RaiseEvent PrintConsoleEvent(msg)
    End Sub

    Private Sub JTAG_SetProgress(percent As Integer)
        RaiseEvent SetProgressEvent(percent)
    End Sub

    Private Sub JTAG_OnBSRConnected(JTAG_IF As JTAG_IF)
        RaiseEvent DetectEvent_Connected(JTAG_IF.BSR_IF, 4096, FlashAccess.ReadWriteErase)
    End Sub

#End Region

    Public Function AddDevice(usb_dev As FCUSB_DEVICE, allow_multiple As Boolean) As Boolean
        Dim fc_hw As FlashcatHardware
        fc_hw.JTAG_IF = New JTAG_IF(Me, usb_dev)
        fc_hw.FCUSB_USB = usb_dev
        fc_hw.DetectEvent = New FcDetectDevice(FCUSB_IF, usb_dev)

        AddHandler fc_hw.DetectEvent.Connected_Event, AddressOf OnConnectedEvent_Connected
        AddHandler fc_hw.DetectEvent.Connected_Peripheral, AddressOf OnConnectedEvent_Peripheral
        AddHandler fc_hw.JTAG_IF.ExecuteScript, AddressOf JTAG_ScriptExecute
        AddHandler fc_hw.JTAG_IF.PrintConsoleEvent, AddressOf JTAG_PrintConsole
        AddHandler fc_hw.JTAG_IF.SetProgressEvent, AddressOf JTAG_SetProgress
        AddHandler fc_hw.JTAG_IF.BSR_Connected, AddressOf JTAG_OnBSRConnected

        If allow_multiple Then
            AddHandler usb_dev.SetProgressEvent, AddressOf OnDeviceUpdateProgress
            MyFcUsbDevices.Add(fc_hw)
            Return True
        Else
            If (MyFcUsbDevices.Count = 0) Then
                AddHandler usb_dev.SetProgressEvent, AddressOf OnDeviceUpdateProgress
                MyFcUsbDevices.Add(fc_hw)
            ElseIf MyFcUsbDevices(0).FCUSB_USB Is usb_dev Then
            Else
                Return False
            End If
            Return True
        End If
    End Function

    Public Function RemoveDevice(fcusb As FCUSB_DEVICE) As Boolean
        For Each dev In MyFcUsbDevices
            If dev.FCUSB_USB Is fcusb Then
                MyFcUsbDevices.Remove(dev)
                dev.FCUSB_USB = Nothing
                MEM_IF.Remove(fcusb)
                Return True
            End If
        Next
        Return False
    End Function

    Public Function GetDevice(Optional index As Integer = 0) As FCUSB_DEVICE
        If (MyFcUsbDevices.Count > index) Then
            Return Me.MyFcUsbDevices(index).FCUSB_USB
        Else
            Return Nothing
        End If
    End Function

    Public Function GetDeviceAll() As FCUSB_DEVICE()
        If MyFcUsbDevices.Count = 0 Then Return Nothing
        Dim fc(MyFcUsbDevices.Count - 1) As FCUSB_DEVICE
        For i = 0 To fc.Length - 1
            fc(i) = Me.MyFcUsbDevices(i).FCUSB_USB
        Next
        Return fc
    End Function

    Public Function GetDeviceCount() As Integer
        Return Me.MyFcUsbDevices.Count
    End Function

    Public Function GetJTAG(fcusb As FCUSB_DEVICE) As JTAG_IF
        For Each dev In MyFcUsbDevices
            If dev.FCUSB_USB Is fcusb Then
                Return dev.JTAG_IF
            End If
        Next
        Return Nothing
    End Function

    Public Function DetectDevice(fcusb As FCUSB_DEVICE, params As DetectParams) As Boolean
        For Each dev In MyFcUsbDevices
            If dev.FCUSB_USB Is fcusb Then
                Return dev.DetectEvent.DetectDevice(params)
            End If
        Next
        Return False
    End Function

    Public Sub PrintConsole(msg As String)
        RaiseEvent PrintConsoleEvent(msg)
    End Sub

    Public Sub SetStatus(msg As String)
        RaiseEvent SetStatusEvent(msg)
    End Sub

    Public Sub SetProgress(percent As Integer)
        RaiseEvent SetProgressEvent(percent)
    End Sub

    Public Sub LoadLanguage(lange_resource_manager As ResourceManager)
        Me.MyResourceManager = lange_resource_manager
    End Sub

    Public Sub PrintResourceManger(resource_name As String, Optional arg1 As String = "", Optional arg2 As String = "")
        If MyResourceManager Is Nothing Then Exit Sub
        Dim resource_str As String = MyResourceManager.GetString(resource_name)
        If String.IsNullOrEmpty(arg1) Then
            PrintConsole(resource_str)
        ElseIf String.IsNullOrEmpty(arg2) Then
            Dim parsed_str = String.Format(resource_str, arg1)
            PrintConsole(parsed_str)
        Else
            Dim parsed_str = String.Format(resource_str, arg1, arg2)
            PrintConsole(parsed_str)
        End If
    End Sub

    Public Function GetResourceString(resource_name As String, Optional default_response As String = "") As String
        If MyResourceManager IsNot Nothing Then
            Dim response = MyResourceManager.GetString(resource_name)
            If response IsNot Nothing Then Return response
        End If
        Return default_response
    End Function

End Class

Public Structure FlashcatHardware
    Public FCUSB_USB As FCUSB_DEVICE
    Public JTAG_IF As JTAG_IF
    Public DetectEvent As FcDetectDevice
End Structure