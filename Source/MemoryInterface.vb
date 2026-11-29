'COPYRIGHT EMBEDDEDCOMPUTERS.NET 2025 - ALL RIGHTS RESERVED
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: this class creates a flash memory interface that is used by the main program

Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.MemControl
Imports FlashcatUSB.USB

Public Class MemoryInterface
    Private MyDevices As New List(Of MemoryDeviceInstance)
    Private Parent As FlashcatInterface

    Sub New(parent As FlashcatInterface)
        Me.Parent = parent
    End Sub

    Public ReadOnly Property DeviceCount As Integer
        Get
            Return MyDevices.Count
        End Get
    End Property

    Public Sub Clear()
        MyDevices.Clear() 'Remove all devices
    End Sub

    Public Function GetDevices() As MemoryDeviceInstance()
        If MyDevices.Count = 0 Then Return Nothing
        Return MyDevices.ToArray()
    End Function

    Public Function Add(PRG_IF As MemoryDeviceUSB, Access As FlashAccess) As MemoryDeviceInstance
        Dim memDev As New MemoryDeviceInstance(Me.Parent, PRG_IF, Access)
        If PRG_IF.GetUsbDevice().HWBOARD = USB.FCUSB_BOARD.ATMEL_DFU Then
            memDev.FlashType = MemoryType.DFU_MODE
        ElseIf PRG_IF.GetType() Is GetType(PARALLEL_NOR_JTAG) Then
            memDev.FlashType = MemoryType.JTAG_CFI
        ElseIf PRG_IF.GetType() Is GetType(SPI_NOR_JTAG) Then
            memDev.FlashType = MemoryType.JTAG_SPI
        Else
            memDev.FlashType = PRG_IF.GetDevice().FLASH_TYPE
        End If
        MyDevices.Add(memDev)
        Return memDev
    End Function

    Public Sub Remove(device As MemoryDeviceInstance)
        MyDevices.Remove(device)
    End Sub

    Public Sub Remove(usb_device As FCUSB_DEVICE)
        For Each dev In MyDevices
            Dim mem_usb = dev.PRG_IF.GetUsbDevice()
            If mem_usb Is usb_device Then
                MyDevices.Remove(dev)
                Exit Sub
            End If
        Next
    End Sub

    Public Function GetDevice(index As Integer) As MemoryDeviceInstance
        If index >= MyDevices.Count Then Return Nothing
        Return MyDevices(index)
    End Function

    Public Class MemoryDeviceInstance
        Public FCUSB_IF As FlashcatInterface
        Public PRG_IF As MemoryDeviceUSB
        Public ACCESS As FlashAccess

        Public ReadOnly Property Name As String 'Name of the flash device (mfg and part number)
        Public ReadOnly Property Size As Long 'Number of bytes of the memory device
        Public Property BaseAddress As UInt32 = 0 'Only changes for JTAG devices
        Public Property FlashType As MemoryType = MemoryType.UNSPECIFIED
        Public Property [ReadOnly] As Boolean = False 'Set to true to disable write/erase functions
        Public Property PreferredBlockSize As Int32 = 32768 'Number of bytes to program to devices that don't use sector/block sizes
        Public Property VendorMenu As Object = Nothing 'Control
        Private Property IsErasing As Boolean = False
        Public Property IsBulkErasing As Boolean = False
        Private Property IsReading As Boolean = False
        Private Property IsWriting As Boolean = False
        Public Property IsTaskRunning As Boolean = False
        Public Property RetryWriteCount As Integer = 0
        Public Property NAND_SkipBadBlock As Boolean = False

        Public BinarySwap As Utilities.BitSwap = Nothing

        Public ReadOnly Property IsBusy As Boolean
            Get
                If Me.IsErasing Or Me.IsReading Or Me.IsWriting Or Me.IsBulkErasing Then Return True
                Return False
            End Get
        End Property

        Public Event PrintConsole(msg As String)
        Public Event SetStatus(msg As String)
        Public Event WriteOperationSucceded(mydev As MemoryDeviceInstance, x As XFER_Operation)
        Public Event WriteOperationFailed(mydev As MemoryDeviceInstance, Params As WriteParameters, ByRef ContinueOperation As Boolean)

        Private InterfaceLock As New Object

        Sub New(parent As FlashcatInterface, PRG_IF As MemoryDeviceUSB, Access As FlashAccess)
            Me.FCUSB_IF = parent
            Me.ACCESS = Access
            Me.PRG_IF = PRG_IF
            Me.Name = PRG_IF.DeviceName
            Me.Size = PRG_IF.DeviceSize
        End Sub

        Public Sub WriteSuccessful(x As XFER_Operation)
            RaiseEvent WriteOperationSucceded(Me, x)
        End Sub


#Region "GUI Attached Controls"
        Public Event ControlsDisable(show_cancel As Boolean)
        Public Event ControlsEnable()
        Public Event ControlsRefresh()

        Public Sub Controls_Disable(Optional show_cancel As Boolean = False)
            RaiseEvent ControlsDisable(show_cancel)
        End Sub

        Public Sub Controls_Enable()
            RaiseEvent ControlsEnable()
        End Sub

        Public Sub Controls_Refresh()
            RaiseEvent ControlsRefresh()
        End Sub

#End Region

        Public Class StatusCallback
            Public UpdateOperation As [Delegate] '(Int, Int) 1=Read,2=Write,3=Verify,4=Erasing,5=Error
            Public UpdateBase As [Delegate] '(Int, Long) Updates the base address we are erasing/reading/writing
            Public UpdateTask As [Delegate] '(Int, String) Contains the task we are doing
            Public UpdateSpeed As [Delegate] '(Int, String) This is used to update a speed text label
            Public UpdatePercent As [Delegate] '(Int, Int) This is the percent complete
        End Class

        Private Function WaitForNotBusy() As Boolean
            Dim i As Integer = 0
            Do While Me.IsBusy
                Threading.Thread.Sleep(5)
                i += 1
                If i = 1000 Then Return False '10 second timeout
            Loop
            Return True
        End Function

        Public Function ReadBytes(base_addr As Long, count As Long, Optional callback As StatusCallback = Nothing) As Byte()
            Dim data_out() As Byte = Nothing
            Using n As New IO.MemoryStream
                Dim f_params As New ReadParameters
                f_params.Address = base_addr
                f_params.Count = count
                If callback IsNot Nothing Then
                    f_params.Status = callback
                End If
                If ReadStream(n, f_params) Then
                    data_out = n.GetBuffer()
                    ReDim Preserve data_out(CInt(n.Length) - 1)
                End If
            End Using
            Return data_out
        End Function

        Public Function WriteBytes(mem_addr As Long, mem_data() As Byte, verify_wr As Boolean, disable_se As Boolean, Optional callback As StatusCallback = Nothing) As Boolean
            Try
                Dim f_params As New WriteParameters
                f_params.Address = mem_addr
                f_params.BytesLeft = mem_data.Length
                f_params.Verify = verify_wr
                f_params.DisableSectorErase = disable_se
                If callback IsNot Nothing Then
                    f_params.Status = callback
                End If
                Using n As New IO.MemoryStream(mem_data)
                    Return WriteStream(n, f_params)
                End Using
            Catch ex As Exception
                Return False
            End Try
        End Function

        Public Function ReadStream(data_stream As IO.Stream, Params As ReadParameters) As Boolean
            If (Threading.Thread.CurrentThread.Name Is Nothing) Then
                Dim td_int As Integer = Threading.Thread.CurrentThread.ManagedThreadId
                Threading.Thread.CurrentThread.Name = "MemIf.ReadStream_" & td_int
            End If
            If Params.Timer IsNot Nothing Then Params.Timer.Start()
            Try
                Dim TansferByteSize As Integer = Me.PreferredBlockSize
                Dim Loops As Integer = CInt(Math.Ceiling(Params.Count / TansferByteSize)) 'Calcuates iterations
                Dim read_buffer() As Byte 'Temp Byte buffer
                Dim BytesRead As Long = 0 'Number of bytes read from the Flash device
                If Params.Status.UpdateOperation IsNot Nothing Then
                    Params.Status.UpdateOperation.DynamicInvoke(Params.Index, 1) 'READ IMG
                End If
                If Params.Status.UpdateTask IsNot Nothing Then
                    Dim status_str = FCUSB_IF.GetResourceString("mem_reading_memory", "Reading memory of {0} bytes")
                    Dim rd_label As String = String.Format(status_str, Strings.Format(Params.Count, "#,###"))
                    Params.Status.UpdateTask.DynamicInvoke(Params.Index, rd_label)
                End If
                Dim BytesRemaining As Long = Params.Count
                For i = 1 To Loops
                    Dim buffer_size As Integer
                    If (BytesRemaining > CLng(TansferByteSize)) Then
                        buffer_size = TansferByteSize
                    Else
                        buffer_size = CInt(BytesRemaining)
                    End If
                    Dim FlashAddress As Long = Params.Address + BytesRead
                    If Params.Status.UpdateBase IsNot Nothing Then
                        Params.Status.UpdateBase.DynamicInvoke(Params.Index, FlashAddress)
                    End If
                    If Params.Status.UpdatePercent IsNot Nothing Then
                        Dim percent_done As Single = CSng((i / Loops) * 100) 'Calulate % done
                        Params.Status.UpdatePercent.DynamicInvoke(Params.Index, CInt(percent_done))
                    End If
                    Dim packet_timer As New Stopwatch
                    packet_timer.Start()
                    read_buffer = ReadFlash(FlashAddress, buffer_size)
                    packet_timer.Stop()
                    If Params.AbortOperation OrElse (read_buffer Is Nothing) Then Return False
                    data_stream.Write(read_buffer, 0, buffer_size)
                    BytesRemaining -= buffer_size
                    BytesRead += buffer_size
                    If i = 1 OrElse i = Loops OrElse (i Mod 10 = 0) Then
                        Try
                            Threading.Thread.CurrentThread.Join(10) 'Pump a message
                            If Params.Status.UpdateSpeed IsNot Nothing Then
                                Dim transfer_seconds As Single = CSng(packet_timer.ElapsedMilliseconds) / 1000
                                Dim bytes_per_second As UInt32 = CUInt(Math.Round(buffer_size / transfer_seconds))
                                Dim speed_text As String = UpdateSpeed_GetText(bytes_per_second)
                                Params.Status.UpdateSpeed.DynamicInvoke(Params.Index, speed_text)
                            End If
                            data_stream.Flush()
                        Catch ex As Exception
                        End Try
                    End If
                Next
                Return True
            Catch ex As Exception
                Me.FCUSB_IF.PrintConsole("Error in ReadStream")
            Finally
                If Params.Timer IsNot Nothing Then Params.Timer.Stop()
            End Try
            Return False
        End Function

        Public Function WriteStream(data_stream As IO.Stream, params As WriteParameters) As Boolean
            Try : Me.IsTaskRunning = True
                If (Threading.Thread.CurrentThread.Name Is Nothing) Then
                    Dim td_int As Integer = Threading.Thread.CurrentThread.ManagedThreadId
                    Threading.Thread.CurrentThread.Name = "MemIf.WriteBytes_" & td_int
                End If
                If Me.ReadOnly Then Return False
                Try
                    params.Timer = New Stopwatch
                    If (FlashType = MemoryType.OTP_EPROM) Then
                        Return WriteBytes_EPROM(data_stream, params)
                    ElseIf (FlashType = MemoryType.SERIAL_SWI) Then
                        Return WriteBytes_EPROM(data_stream, params)
                    ElseIf (Me.PRG_IF.GetEraseRequirement() = EraseRequirement.ByPage) Then
                        Return WriteBytes_ByPage(data_stream, params)
                    ElseIf (Me.PRG_IF.GetEraseRequirement() = EraseRequirement.ByPage_NoErase) Then
                        Return WriteBytes_ByPage(data_stream, params)
                    ElseIf (Me.PRG_IF.GetEraseRequirement() = EraseRequirement.NotRequired) Then
                        Return WriteBytes_ByPage(data_stream, params)
                    Else
                        Return WriteBytes_BySector(data_stream, params)
                    End If
                Finally
                    params.Timer.Stop()
                    ReadMode()
                End Try
            Catch ex As Exception
            Finally
                Me.IsTaskRunning = False
            End Try
            Return False
        End Function

        Private Function WriteBytes_BySector(data_stream As IO.Stream, Params As WriteParameters) As Boolean
            Me.WaitUntilReady() 'Some flash devices requires us to wait before sending data
            Dim TotalSectors As Integer = GetSectorCount()
            Params.BytesTotal = Params.BytesLeft 'Total size of the data we are writing
            Dim percent_done As Single = 0
            For sector_index As Integer = 0 To TotalSectors - 1
                Dim sector As SectorInfo = GetSectorInfo(sector_index)
                Dim sector_start As Long = sector.BaseAddress 'First byte of the sector
                Dim sector_end As Long = sector_start + sector.Size - 1L 'Last byte of the sector
                If (Params.Address >= sector_start) And (Params.Address <= sector_end) Then 'This sector contains data we want to change
                    Dim SectorData(sector.Size - 1) As Byte 'The array that will contain the sector data to write
                    Dim SectorStart As Long = (Params.Address - sector.BaseAddress) 'This is where in the sector we are going to fill from stream
                    Dim SectorEnd As Long = Math.Min(sector.Size, (SectorStart + Params.BytesLeft)) - 1  'This is where we will stop filling from stream
                    Dim StreamCount As Integer = CInt((SectorEnd - SectorStart) + 1) 'This is the number of bytes we are going to read for this sector
                    If (SectorStart > 0) Then 'We need to fill beginning
                        Dim data_segment() As Byte = ReadFlash(sector.BaseAddress, CInt(SectorStart))
                        Array.Copy(data_segment, 0, SectorData, 0, data_segment.Length)
                        Params.Address = sector.BaseAddress 'This is to adjust the base address, as we are going to write data before our starting point
                    End If
#If NET9_0 Then
                    data_stream.ReadExactly(SectorData, CInt(SectorStart), StreamCount) 'This reads data from our stream
#Else
                    data_stream.Read(SectorData, CInt(SectorStart), StreamCount) 'This reads data from our stream
#End If
                    If (SectorEnd < (sector.Size - 1)) Then 'We need to fill the end
                        WaitUntilReady()
                        Dim BytesNeeded As Integer = CInt(sector.Size - (SectorEnd + 1))
                        Dim data_segment() As Byte = ReadFlash(sector.BaseAddress + SectorEnd + 1L, BytesNeeded)
                        Array.Copy(data_segment, 0, SectorData, SectorEnd + 1, data_segment.Length)
                    End If
                    Dim WriteResult = WriteBytes_EraseSectorAndWrite(sector_index, SectorData, Params) 'Writes data
                    If Params.AbortOperation Then Return False
                    Threading.Thread.CurrentThread.Join(10) 'Pump a message
                    If WriteResult Then
                        Params.BytesWritten += SectorData.Length
                        Params.BytesLeft -= StreamCount
                        Params.Address = sector.BaseAddress + sector.Size
                        percent_done = CSng(CSng((Params.BytesWritten) / CSng(Params.BytesTotal)) * 100)
                        If Params.Status.UpdateSpeed IsNot Nothing Then
                            Dim bytes_per_second As UInt32 = CUInt(Math.Round(Params.BytesWritten / (Params.Timer.ElapsedMilliseconds / 1000)))
                            Dim speed_text As String = UpdateSpeed_GetText(bytes_per_second)
                            Params.Status.UpdateSpeed.DynamicInvoke(Params.Index, speed_text)
                        End If
                        Params.Status.UpdatePercent?.DynamicInvoke(Params.Index, CInt(percent_done))
                    ElseIf ((FlashType = MemoryType.PARALLEL_NAND) OrElse (FlashType = MemoryType.SERIAL_NAND)) AndAlso (Me.NAND_SkipBadBlock) Then
                        If (sector_index = TotalSectors - 1) Then Return False 'No more blocks to write
                        data_stream.Position -= StreamCount 'We are going to re-write these bytes to the next block
                        Params.Address += SectorData.Length 'and to this base address
                    Else
                        Return False
                    End If
                    If Params.BytesLeft = 0 Then data_stream.Dispose() : Exit For
                End If
            Next
            Return True 'Operation was successful
        End Function

        Private Function WriteBytes_EraseSectorAndWrite(ByRef sector As Integer, data_to_write() As Byte, Params As WriteParameters) As Boolean
            Try
                Dim erase_req = Me.PRG_IF.GetEraseRequirement()
                Dim FailedAttempts As Integer = 0
                Dim ReadResult As Boolean
                Dim status_label As String
                Do
                    Params.Status.UpdateBase?.DynamicInvoke(Params.Index, Params.Address)
                    If Params.AbortOperation Then Return False
                    If ((Not Params.DisableSectorErase)) Then
                        If (erase_req = EraseRequirement.BySector) Then
                            Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 4) 'ERASE IMG
                            status_label = FCUSB_IF.GetResourceString("mem_erasing_sector", "Erasing memory sector")
                            Params.Status.UpdateTask?.DynamicInvoke(Params.Index, status_label)
                            If (Not EraseSector(sector)) Then
                                Me.FCUSB_IF.PrintConsole("Failed to erase memory at address: 0x" & Hex(Params.Address).PadLeft(8, "0"c))
                                If Not GetMessageBoxForSectorErase(Params.Address, sector) Then Return False
                            End If
                        ElseIf (erase_req = EraseRequirement.EntireDevice AndAlso sector = 0) Then
                            Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 4) 'ERASE IMG
                            status_label = FCUSB_IF.GetResourceString("mem_erasing_device", "Erasing memory device")
                            Params.Status.UpdateTask?.DynamicInvoke(Params.Index, status_label)
                            If (Not EraseFlash()) Then
                                Me.FCUSB_IF.PrintConsole("Failed to erase entire memory device")
                                If Not GetMessageBoxForSectorErase(Params.Address, sector) Then Return False
                            End If
                        End If
                    End If
                    Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 2) 'WRITE IMG
                    status_label = FCUSB_IF.GetResourceString("mem_writing_memory", "Writing memory with {0} bytes")
                    Dim wr_label As String = String.Format(status_label, Format(data_to_write.Length, "#,###"))
                    Params.Status.UpdateTask?.DynamicInvoke(Params.Index, wr_label)
                    Dim WriteSucess = WriteSector(sector, data_to_write, Params) 'Turns on/off stopwatch
                    If Params.AbortOperation Or Not WriteSucess Then Return False
                    If Params.Verify Then 'Verify is enabled and we are monitoring this
                        Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 3) 'VERIFY IMG
                        status_label = FCUSB_IF.GetResourceString("mem_verify_data", "Verifying written data")
                        Params.Status.UpdateTask?.DynamicInvoke(Params.Index, status_label)
                        If (Me.FlashType = MemoryType.PARALLEL_NOR) Then
                            Utilities.Sleep(200) 'Some older devices need a delay here after writing data (such as AM29F040B)
                        End If
                        ReadResult = WriteBytes_VerifyWrite(Params.Address, data_to_write)
                        If Params.AbortOperation Then Return False
                        If ReadResult Then
                            FailedAttempts = 0
                            status_label = FCUSB_IF.GetResourceString("mem_verify_okay", "Data verification was successful")
                            Params.Status.UpdateTask?.DynamicInvoke(Params.Index, status_label)
                        Else
                            If (FailedAttempts = Me.RetryWriteCount) Then
                                If (FlashType = FlashMemory.MemoryType.PARALLEL_NAND) Then
                                    Dim PNAND_IF As PNAND_Programmer = CType(Me.PRG_IF, PNAND_Programmer)
                                    Dim n_dev As P_NAND = PNAND_IF.MyFlashDevice
                                    Dim page_addr As Integer = FCUSB_IF.NAND_LayoutTool.GetNandPageAddress(n_dev, Params.Address, PNAND_IF.MemoryArea)
                                    Dim block_addr As UInt32 = CUInt(page_addr \ n_dev.PAGE_COUNT)
                                    status_label = FCUSB_IF.GetResourceString("mem_bad_nand_block", "BAD NAND BLOCK at page index: 0x{0} (block index: {1})")
                                    Me.FCUSB_IF.PrintConsole(String.Format(status_label, Hex(page_addr).PadLeft(6, "0"c), block_addr))
                                    Return False
                                ElseIf (FlashType = FlashMemory.MemoryType.SERIAL_NAND) Then
                                    Dim SNAND_IF As SPINAND_Programmer = CType(Me.PRG_IF, SPINAND_Programmer)
                                    Dim n_dev As SPI_NAND = DirectCast(SNAND_IF.MyFlashDevice, SPI_NAND)
                                    Dim page_addr As Integer = FCUSB_IF.NAND_LayoutTool.GetNandPageAddress(n_dev, Params.Address, SNAND_IF.MemoryArea)
                                    Dim block_addr As UInt32 = CUInt(page_addr \ n_dev.PAGE_COUNT)
                                    status_label = FCUSB_IF.GetResourceString("mem_bad_nand_block", "BAD NAND BLOCK at page index: 0x{0} (block index: {1})")
                                    Me.FCUSB_IF.PrintConsole(String.Format(status_label, Hex(page_addr).PadLeft(6, "0"c), block_addr))
                                    Return False
                                Else
                                    Dim mem_verify_str = FCUSB_IF.GetResourceString("mem_verify_failed_at", "Data verification failed at 0x{0}")
                                    Me.FCUSB_IF.PrintConsole(String.Format(mem_verify_str, Hex(Params.Address)))
                                    Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 5) 'ERROR IMG
                                    If Params.Status.UpdateTask IsNot Nothing Then
                                        Dim mem_verify_failed_str = FCUSB_IF.GetResourceString("mem_verify_failed", "Data verification failed!")
                                        Params.Status.UpdateTask.DynamicInvoke(Params.Index, mem_verify_failed_str)
                                        Utilities.Sleep(1000)
                                    End If
                                    Dim ContinueProg As Boolean = False
                                    RaiseEvent WriteOperationFailed(Me, Params, ContinueProg)
                                    Return ContinueProg
                                End If
                            End If
                            FailedAttempts += 1
                            Utilities.Sleep(500)
                        End If
                    Else
                        ReadResult = True 'We are skiping verification
                    End If
                Loop Until ReadResult Or (Not Params.Verify)
            Catch ex As Exception
                Return False 'ERROR
            End Try
            Return True
        End Function

        Private Function WriteBytes_EPROM(data_stream As IO.Stream, Params As WriteParameters) As Boolean
            Try
                Me.WaitUntilReady() 'Some flash devices requires us to wait before sending data
                CType(Me.PRG_IF, EPROM_Programmer).Write_Begin() 'Some devices need time to prepare
                Dim FailedAttempts As Integer = 0
                Dim BlockSize As Integer = 8192
                While (Params.BytesLeft > 0)
                    If Params.AbortOperation Then Return False
                    Dim PacketSize As Integer = CInt(Params.BytesLeft)
                    If (PacketSize > BlockSize) Then PacketSize = BlockSize
                    Params.Status.UpdateBase?.DynamicInvoke(Params.Index, Params.Address)
                    Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 2) 'WRITE IMG
                    Dim status_label = FCUSB_IF.GetResourceString("mem_writing_memory", "Writing memory with {0} bytes")
                    Dim wr_label As String = String.Format(status_label, Format(PacketSize, "#,###"))
                    Params.Status.UpdateTask?.DynamicInvoke(Params.Index, wr_label)
                    Dim packet_data(PacketSize - 1) As Byte
#If NET9_0 Then
                    data_stream.ReadExactly(packet_data, 0, CInt(PacketSize)) 'Reads data from the stream
#Else
                    data_stream.Read(packet_data, 0, CInt(PacketSize)) 'Reads data from the stream
#End If
                    Params.Timer.Start()
                    Dim write_result As Boolean = Me.PRG_IF.WriteData(Params.Address, packet_data, Params)
                    Params.Timer.Stop()
                    If Not write_result Then Return False
                    If Params.AbortOperation Then Return False
                    Threading.Thread.CurrentThread.Join(10) 'Pump a message
                    If Params.Verify AndAlso FlashType = MemoryType.SERIAL_SWI Then 'Verify is enabled and we are monitoring this
                        If Params.Status.UpdateOperation IsNot Nothing Then Params.Status.UpdateOperation.DynamicInvoke(Params.Index, 3) 'VERIFY IMG
                        status_label = FCUSB_IF.GetResourceString("mem_verify_data", "Verifing written data at {0}")
                        Params.Status.UpdateTask?.DynamicInvoke(Params.Index, status_label)
                        Utilities.Sleep(50)
                        If FlashType = MemoryType.OTP_EPROM Then
                            Me.PRG_IF.ReadData(Params.Address, BlockSize) 'Before we verify, we should read the entire block once
                        End If
                        If WriteBytes_VerifyWrite(Params.Address, packet_data) Then
                            FailedAttempts = 0
                            If Params.Status.UpdateTask IsNot Nothing Then
                                status_label = FCUSB_IF.GetResourceString("mem_verify_okay", "Data verification was successful")
                                Params.Status.UpdateTask.DynamicInvoke(Params.Index, status_label)
                                Utilities.Sleep(500)
                            End If
                        Else
                            If (FailedAttempts = Me.RetryWriteCount) Then
                                Dim status_failed_str = FCUSB_IF.GetResourceString("mem_verify_failed_at", "Data verification failed at 0x{0}")
                                FCUSB_IF.PrintConsole(String.Format(status_failed_str, Params.Address.ToString("X")))
                                Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 5) 'ERROR IMG
                                If Params.Status.UpdateTask IsNot Nothing Then
                                    Dim data_failed = FCUSB_IF.GetResourceString("mem_verify_failed", "Data verification failed!")
                                    Params.Status.UpdateTask.DynamicInvoke(Params.Index, data_failed)
                                    Utilities.Sleep(1000)
                                End If
                                Return False
                            End If
                            FailedAttempts += 1
                            Utilities.Sleep(500)
                        End If
                    End If
                    Params.BytesWritten += PacketSize
                    Params.BytesLeft -= PacketSize
                    Params.Address += PacketSize
                    Try
                        Dim bytes_per_second As UInt32 = CUInt(Math.Round(Params.BytesWritten / (Params.Timer.ElapsedMilliseconds / 1000)))
                        Dim speed_text As String = UpdateSpeed_GetText(bytes_per_second)
                        Params.Status.UpdateSpeed?.DynamicInvoke(Params.Index, speed_text)
                    Catch ex As Exception
                    End Try
                    Dim percent_done As Single = CSng(CSng((Params.BytesWritten) / CSng(Params.BytesTotal)) * 100)
                    Params.Status.UpdatePercent?.DynamicInvoke(Params.Index, CInt(percent_done))
                End While
                Return True 'Operation was successful
            Catch ex As Exception
            Finally

            End Try
            Return False
        End Function

        Private Function WriteBytes_ByPage(data_stream As IO.Stream, Params As WriteParameters) As Boolean
            Try
                Dim TotalSize As Long = Params.BytesLeft
                Dim BytesPerPacket As Integer = Me.PreferredBlockSize
                Dim percent_done As Double = 0
                Dim BytesTransfered As Long = 0
                Do While (Params.BytesLeft > 0)
                    If Params.AbortOperation Then Return False
                    Threading.Thread.CurrentThread.Join(10)
                    Dim PacketSize As Integer = CInt(Math.Min(Params.BytesLeft, CLng(BytesPerPacket)))
                    Dim PagesPerPacket As Integer = (PacketSize \ Me.PRG_IF.PageSize())
                    If PagesPerPacket = 0 Then PagesPerPacket = 1
                    Dim data_to_write(PacketSize - 1) As Byte
#If NET9_0 Then
                    data_stream.ReadExactly(data_to_write, 0, PacketSize) 'Reads data from the stream
#Else
                    data_stream.Read(data_to_write, 0, PacketSize) 'Reads data from the stream
#End If
                    'Write the data and verify
                    Dim WriteResult = WriteBytes_ErasePageAndWrite(Params.Address, data_to_write, Params)
                    If Params.AbortOperation Then Return False
                    Threading.Thread.CurrentThread.Join(10) 'Pump a message
                    If Not WriteResult Then Return False
                    'Increment pointers
                    BytesTransfered += CLng(PacketSize)
                    Params.BytesLeft -= CLng(PacketSize)
                    Params.Address += CLng(PacketSize)
                    percent_done = ((CDbl(BytesTransfered) / CDbl(TotalSize)) * 100)
                    Dim bytes_per_second As UInt32 = CUInt(Math.Round(BytesTransfered / (Params.Timer.ElapsedMilliseconds / 1000)))
                    Dim speed_text As String = UpdateSpeed_GetText(bytes_per_second)
                    Params.Status.UpdateSpeed?.DynamicInvoke(Params.Index, speed_text)
                    Params.Status.UpdatePercent?.DynamicInvoke(Params.Index, CInt(percent_done))
                Loop
                Return True
            Catch ex As Exception
                Return False
            End Try
        End Function

        Private Function WriteBytes_ErasePageAndWrite(ByRef page_address As Long, data_to_write() As Byte, Params As WriteParameters) As Boolean
            Try
                Dim erase_req = Me.PRG_IF.GetEraseRequirement()
                Dim FailedAttempts As Integer = 0
                Dim ReadResult As Boolean
                Dim status_label As String
                Do
                    Params.Status.UpdateBase?.DynamicInvoke(Params.Index, Params.Address)
                    If Params.AbortOperation Then Return False
                    If (Not erase_req = EraseRequirement.ByPage_NoErase) Then 'We need to erase the page(s) first
                        'Erase Page Not Supported Yet
                    End If
                    status_label = FCUSB_IF.GetResourceString("mem_writing_memory", "Writing memory with {0} bytes")
                    Dim wr_label As String = String.Format(status_label, Format(data_to_write.Length, "#,###"))
                    Params.Status.UpdateTask?.DynamicInvoke(Params.Index, wr_label)
                    Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 2) 'WRITE IMG
                    'WRITING DATA
                    Params.Timer.Start()
                    Dim WriteSucess = Me.PRG_IF.WriteData(Params.Address, data_to_write)
                    Params.Timer.Stop()
                    If Params.AbortOperation Or Not WriteSucess Then Return False
                    'END OF WRITING DATA
                    If Params.Verify Then
                        status_label = FCUSB_IF.GetResourceString("mem_verify_data", "Verifying written data")
                        Params.Status.UpdateTask?.DynamicInvoke(Params.Index, status_label)
                        Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 3) 'VERIFY IMG
                        ReadResult = WriteBytes_VerifyWrite(Params.Address, data_to_write)
                        If Params.AbortOperation Then Return False
                        If ReadResult Then
                            FailedAttempts = 0
                            status_label = FCUSB_IF.GetResourceString("mem_verify_okay", "Data verification was successful")
                            Params.Status.UpdateTask?.DynamicInvoke(Params.Index, status_label)
                            'Utilities.Sleep(500) <-- naybe add for i2c?
                        Else 'Write failed
                            If (FailedAttempts = Me.RetryWriteCount) Then
                                Dim mem_verify_str = FCUSB_IF.GetResourceString("mem_verify_failed_at", "Data verification failed at 0x{0}")
                                Me.FCUSB_IF.PrintConsole(String.Format(mem_verify_str, Hex(Params.Address)))
                                Params.Status.UpdateOperation?.DynamicInvoke(Params.Index, 5) 'ERROR IMG
                                If Params.Status.UpdateTask IsNot Nothing Then
                                    Dim mem_verify_failed_str = FCUSB_IF.GetResourceString("mem_verify_failed", "Data verification failed!")
                                    Params.Status.UpdateTask.DynamicInvoke(Params.Index, mem_verify_failed_str)
                                    Utilities.Sleep(1000)
                                End If
                                Dim ContinueProg As Boolean = False
                                RaiseEvent WriteOperationFailed(Me, Params, ContinueProg)
                                Return ContinueProg
                            End If
                            FailedAttempts += 1
                            Utilities.Sleep(500)
                        End If
                    Else
                        ReadResult = True 'We are skiping verification
                    End If
                Loop Until ReadResult Or (Not Params.Verify)
            Catch ex As Exception
                Return False
            End Try
            Return True
        End Function

        Private Function GetSectorInfo(sector_index As Integer) As SectorInfo
            Dim si As SectorInfo
            si.BaseAddress = GetSectorAddress(sector_index)
            si.Size = GetSectorSize(sector_index)
            Return si
        End Function

        Private Structure SectorInfo
            Dim BaseAddress As Long
            Dim Size As Integer
        End Structure

        Private Function WriteBytes_VerifyWrite(BaseAddress As Long, Data() As Byte) As Boolean
            Dim Verify() As Byte 'The data to check against
            Dim MiscountCounter As Integer = 0
            Dim FirstWrongByteIs As Byte = Nothing
            Dim FirstWrongAddr As Integer = 0
            Dim FirstWrongByteShould As Byte = 0
            WaitUntilReady()
            Verify = ReadFlash(BaseAddress, Data.Length)
            If Verify Is Nothing OrElse (Not Verify.Length = Data.Length) Then Return False
            For i As Integer = 0 To Data.Length - 1
                If (Not Data(i) = Verify(i)) Then
                    If MiscountCounter = 0 Then
                        FirstWrongByteIs = Verify(i)
                        FirstWrongByteShould = Data(i)
                        FirstWrongAddr = CInt(BaseAddress + i)
                    End If
                    MiscountCounter = MiscountCounter + 1
                End If
            Next
            If (MiscountCounter = 0) Then 'Verification successful
                Return True
            Else 'Error!
                Dim status = FCUSB_IF.GetResourceString("mem_verify_mismatches", "Address {0}: wrote {1} and read {2} ({3} mismatches)")
                Me.FCUSB_IF.PrintConsole(String.Format(status, "0x" & Hex(FirstWrongAddr), "0x" & Hex(FirstWrongByteShould), "0x" & Hex(FirstWrongByteIs), MiscountCounter))
                Return False 'Error!
            End If
        End Function

        Public Function GetMessageBoxForSectorErase(address As Long, sector_index As Integer) As Boolean
            Dim msg1 = FCUSB_IF.GetResourceString("mem_erase_failed_at", "Failed to erase Flash at address: 0x{0} (sector index: {1})")
            Dim msg2 = FCUSB_IF.GetResourceString("mem_ask_continue", "Continue write operation?")
            Dim msg3 = FCUSB_IF.GetResourceString("mem_erase_failed_title", "Flash erase failed")
            Dim TitleTxt As String = String.Format(msg1, Hex(address).PadLeft(8, "0"c), sector_index)
            TitleTxt &= vbCrLf & vbCrLf & msg2
            If MsgBox(TitleTxt, MsgBoxStyle.YesNo, msg3) = MsgBoxResult.No Then
                Return False 'Stop working
            Else
                Return True
            End If
        End Function

#Region "Protocol Hooks"

        Public Sub WaitUntilReady()
            Me.PRG_IF.WaitUntilReady()
        End Sub

        Public Sub ReadMode()
            If Me.PRG_IF.GetType() Is GetType(BSR_Programmer) Then
                DirectCast(Me.PRG_IF, BSR_Programmer).ResetDevice()
            Else
                Select Case Me.FlashType
                    Case MemoryType.PARALLEL_NOR
                        CType(Me.PRG_IF, PARALLEL_NOR).ResetDevice(0)
                    Case MemoryType.JTAG_CFI
                        CType(Me.PRG_IF, PARALLEL_NOR_JTAG).ResetDevice(0)
                    Case MemoryType.OTP_EPROM
                        CType(Me.PRG_IF, EPROM_Programmer).Read_Mode()
                End Select
            End If
        End Sub
        'Returns nothing on error
        Public Function ReadFlash(Address As Long, Count As Integer) As Byte()
            If Not WaitForNotBusy() Then Return Nothing
            Try : Me.IsReading = True
                Dim data_out() As Byte = Nothing
                Dim data_read_count As Integer = Count
                Dim data_offset As Long = Address
                Dim align As Integer = 0
                If BinarySwap IsNot Nothing Then
                    Dim offset As Integer = BinarySwap.BitSwap_Offset()
                    If (offset > 0) Then align = CInt(Address Mod offset)
                    If (align > 0) Then
                        data_offset -= align
                        data_read_count += align
                        Do Until data_read_count Mod offset = 0
                            data_read_count += 1
                        Loop
                    End If
                End If
                Try : Threading.Monitor.Enter(InterfaceLock)
                    data_out = Me.PRG_IF.ReadData(data_offset, data_read_count)
                Catch ex As Exception
                Finally
                    Threading.Monitor.Exit(InterfaceLock)
                End Try
                If data_out Is Nothing Then Return Nothing 'Read operation failed
                BinarySwap?.BitSwap_Reverse(data_out)
                If (align > 0) Then
                    Dim processed_data(Count - 1) As Byte
                    Array.Copy(data_out, align, processed_data, 0, processed_data.Length)
                    Return processed_data
                Else
                    Return data_out
                End If
            Finally
                Me.IsReading = False
            End Try
        End Function

        Public Function EraseFlash() As Boolean
            If Not WaitForNotBusy() Then Return False
            Try : Threading.Monitor.Enter(InterfaceLock)
                Me.IsBulkErasing = True
                Me.PRG_IF.EraseDevice()
            Finally
                Threading.Monitor.Exit(InterfaceLock)
                Me.IsBulkErasing = False
            End Try
            Return True
        End Function

        Public Function EraseSector(sector_index As Integer) As Boolean
            Dim EraseSucess As Boolean = False
            If Not WaitForNotBusy() Then Return False
            Try : Threading.Monitor.Enter(InterfaceLock)
                Me.IsErasing = True
                EraseSucess = Me.PRG_IF.SectorErase(sector_index)
            Finally
                Me.IsErasing = False
                Threading.Monitor.Exit(InterfaceLock)
            End Try
            Return EraseSucess
        End Function

        Public Function WriteSector(sector_index As Integer, Data() As Byte, Params As WriteParameters) As Boolean
            Dim WriteSucess As Boolean = False
            If Not WaitForNotBusy() Then Return False
            Try : Threading.Monitor.Enter(InterfaceLock)
                Me.IsWriting = True
                Dim DataToWrite(Data.Length - 1) As Byte
                Array.Copy(Data, DataToWrite, Data.Length)
                BinarySwap?.BitSwap_Forward(DataToWrite)
                If Params IsNot Nothing Then Params.Timer.Start()
                WriteSucess = Me.PRG_IF.SectorWrite(sector_index, DataToWrite, Params)
                If Params IsNot Nothing Then Params.Timer.Stop()
            Finally
                Me.IsWriting = False
                Threading.Monitor.Exit(InterfaceLock)
            End Try
            Return WriteSucess
        End Function

        Public Function GetSectorCount() As Integer
            Return Me.PRG_IF.SectorCount()
        End Function

        Public Function GetSectorSize(sector_index As Integer) As Integer
            Return Me.PRG_IF.SectorSize(sector_index)
        End Function

        Public Function GetSectorAddress(sector_index As Integer) As Long
            Return Me.PRG_IF.SectorFind(sector_index)
        End Function

        Public Function GetSectorIndex(memory_address As Long) As Integer
            Dim s_count As Integer = Me.GetSectorCount()
            For sector_int As Integer = 0 To CInt(s_count) - 1
                Dim sector As SectorInfo = Me.GetSectorInfo(sector_int)
                If memory_address >= sector.BaseAddress AndAlso memory_address < (sector.BaseAddress + sector.Size) Then
                    Return sector_int
                End If
            Next
            Return 0
        End Function

#End Region

    End Class

    Public Sub AbortOperations()
        Try
            Dim Counter As Integer = 0
            For Each memdev In MyDevices
                Do While memdev.IsBusy
                    Utilities.Sleep(100)
                    Counter += 1
                    If Counter = 100 Then Exit Sub '10 seconds
                Loop
            Next
        Catch ex As Exception
        End Try
    End Sub

    Private Shared Function UpdateSpeed_GetText(bytes_per_second As UInt32) As String
        Dim speed_str As String
        If (bytes_per_second > (Mb008 - 1)) Then '1MB or higher
            speed_str = Format((CSng(bytes_per_second) / CSng(Mb008)), "#,###.000") & " MB/s"
        ElseIf (bytes_per_second > 8191) Then
            speed_str = Format((CSng(bytes_per_second) / CSng(1024)), "#,###.00") & " KB/s"
        Else
            speed_str = Format(bytes_per_second, "#,###") & " B/s"
        End If
        Return speed_str
    End Function

    Public Shared Function CreateProgrammer(fcusb As FlashcatInterface, usb_dev As FCUSB_DEVICE, Optional override As DeviceMode = DeviceMode.NotSelected) As MemoryDeviceUSB
        Dim PROG_IF As MemoryDeviceUSB = Nothing
        Dim desired_mode As DeviceMode = override
        If override = DeviceMode.NotSelected Then
            desired_mode = fcusb.Mode
        End If
        Select Case desired_mode
            Case DeviceMode.SPI
                PROG_IF = New SPI.SPI_Programmer(fcusb, usb_dev)
            Case DeviceMode.SQI
                PROG_IF = New SPI.SQI_Programmer(fcusb, usb_dev)
            Case DeviceMode.SPI_NAND
                PROG_IF = New SPINAND_Programmer(fcusb, usb_dev)
            Case DeviceMode.PNOR, DeviceMode.P_EEPROM
                PROG_IF = New PARALLEL_NOR(fcusb, usb_dev)
            Case DeviceMode.PNAND
                PROG_IF = New PNAND_Programmer(fcusb, usb_dev)
            Case DeviceMode.FWH
                PROG_IF = New FWH_Programmer(fcusb, usb_dev)
            Case DeviceMode.EPROM
                PROG_IF = New EPROM_Programmer(fcusb, usb_dev)
            Case DeviceMode.HyperFlash
                PROG_IF = New HF_Programmer(fcusb, usb_dev)
            Case DeviceMode.I2C_EEPROM
                PROG_IF = New I2C_Programmer(fcusb, usb_dev)
            Case DeviceMode.Microwire
                PROG_IF = New Microwire_Programmer(fcusb, usb_dev)
            Case DeviceMode.ONE_WIRE
                PROG_IF = New SWI_Programmer(fcusb, usb_dev)
            Case DeviceMode.SPI_EEPROM
                PROG_IF = New SPI.SPI_Programmer(fcusb, usb_dev)
            Case DeviceMode.DFU
                PROG_IF = New DFU_Programmer(fcusb, usb_dev)
            Case DeviceMode.EMMC
                PROG_IF = New EMMC_Programmer(fcusb, usb_dev)
            Case DeviceMode.PRAW
                PROG_IF = New RAW_Programmer(fcusb, usb_dev)
            Case DeviceMode.ATF750C
                PROG_IF = New GAL_Programmer(fcusb, usb_dev)
            Case Else
                Return Nothing
        End Select
        Return PROG_IF
    End Function

End Class
