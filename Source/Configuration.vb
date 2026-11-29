
Public Module Configuration
    Public Const FC_BUILD As Integer = 675
    Public Const PRO_PCB5_FW As Single = 1.19F 'This is the embedded firmware version for pro
    Public Const MACH1_PCB2_FW As Single = 2.36F 'Firmware version for Mach1
    Public Const XPORT_PCB2_FW As Single = 5.36F 'XPORT PCB 2.x
    Public Const CLASSIC_FW As Single = 4.58F 'Min revision allowed for classic (PCB 2.x)
    Public Const MACH1_FGPA_3V3 As UInt32 = &HAF330007UI
    Public Const MACH1_FGPA_1V8 As UInt32 = &HAF180007UI
    Public Const MACH1_SPI_3V3 As UInt32 = &HAF330102UI 'Passthrough for SPI
    Public Const MACH1_SPI_1V8 As UInt32 = &HAF180103UI 'Passthrough for SPI
    Public Const MACH1_EMMC_3V3 As UInt32 = &HAF330203UI
    Public Const MACH1_EMMC_1V8 As UInt32 = &HAF180203UI
End Module

