
Public Enum DeviceMode As Byte
    NotSelected = 0
    SPI = 1
    JTAG = 2
    I2C_EEPROM = 3
    SPI_EEPROM = 4
    PNOR = 5
    PNAND = 6
    ONE_WIRE = 7
    SPI_NAND = 8
    EPROM = 9
    HyperFlash = 10
    Microwire = 11
    SQI = 12
    EMMC = 13
    FWH = 14
    DFU = 15
    P_EEPROM = 16
    PRAW = 17 ' Read-only ROM, RAM or FeRAM
    ATF750C = 18 'CPLD
    Unspecified = 20
End Enum
' Protocols for parallel NOR/NAND devices
Public Enum MEM_PROTOCOL As Byte
    NOR_X8 = 1
    NOR_X8_DQ15 = 2     'X8 device that uses DQ15 for A0
    NOR_X16_BYTE = 3    'X16 device in byte mode (uses DQ15 for LSB)
    NOR_X16_WORD = 4    'A0-A26 = (ADDR>>1); ADDR+=2
    NOR_X16_LEGACY = 5  'A0-A26 = (ADDR); ADDR+=2; A0 is ignored
    NAND_X8_ASYNC = 6
    NAND_X16_ASYNC = 7
    FWH = 8
    HYPERFLASH = 9
    EPROM_X8 = 10
    EPROM_X16 = 11
    AT28C_X8 = 12 'AT28C256 PARALLEL EEPROM etc.
    AT28C_X16 = 13 'Bonded mode
    EMMC = 14
    SRAM_X8_SP = 15 'Special mode used for CY7C1079DV33 SRAM
    NOR_X16_FLASHFILE = 16 'X16 Legacy devices such as 28F016A
    NOR_X8_28F = 17 'X8 mode for X16 S28F devices
    EPROM_PLLC_X8 = 18 'X8 mode for AT27C040 (WE=>A18, and CE=>WE programming)
    EPROM_INTEL_X8 = 19 'Mode for A28F512
    EPROM_MXIC_X16 = 20 'MX29F1615
End Enum

Public Enum E_RAW_TYPE
    NONE = 0
    ROM = 1
    RAM = 2
End Enum

Public Enum E_BUS_WIDTH As Integer  'Number of bits transfered per operation
    X0 = 0 'Default
    X8 = 8
    X16 = 16
End Enum

Public Enum E_PARALLEL_SECTOR As UInt16
    Standard = 1 '0x5555=0xAA;0x2AAA=0x55;0x5555=0x80;0x5555=0xAA;0x2AAA=0x55;SA=0x30
    Intel = 2 'SA=0x50;SA=0x60;SA=0xD0,SR.7,SA=0x20;SA=0xD0,SR.7 (used by Intel/Sharp devices)
End Enum

Public Enum E_PARALLEL_CHIPERASE As UInt16
    Standard = 1 '0x5555=0xAA;0x2AAA=0x55;0x5555=0x80;0x5555=0xAA;0x2AAA=0x55;0x5555=0x10
    Intel = 2 '0x00=0x30;0x00=0xD0; (used by Intel/Sharp devices)
    EEPROM = 3
End Enum

Public Enum E_PARALLEL_WRITEDATA As UInt16
    Standard = 1 '0x5555=0xAA;0x2AAA=0x55;0x5555=0xA0;SA=DATA;DELAY
    Intel = 2 'SA=0x40;SA=DATA;SR.7
    Bypass = 3 '0x555=0xAA;0x2AA=55;0x555=20;(0x00=0xA0;SA=DATA;...)0x00=0x90;0x00=0x00
    Page = 4 '0x5555,0x2AAA,0x5555;(BA/DATA)
    Buffer_1 = 5 '0xE8...0xD0 (Used by Intel/Sharp)
    Buffer_2 = 6 '0x555=0xAA,0x2AA=0x55,SA=0x25,SA=(WC-1).. (Used by Spanion/Cypress)
    EPROM_X8 = 7 '8-BIT EPROM DEVICE
    EPROM_X16 = 8 '16-BIT EPROM DEVICE
    AT90C_X8 = 9 '8-bit ATMEL AT90C EEPROM device
    AT90C_X16 = 10 '16-bit ATMEL AT90C EEPROM device
    Raw = 11 'Does not use algorithum (X8/X16 supported)
    Raw_X8SP = 12 'Special variant that swaps IO/ADDR (i.e. CY7C1079DV33)
End Enum

Public Enum ConsoleTask As Byte
    NoTask
    Help
    Check
    Detect
    ReadMemory
    WriteMemory
    EraseMemory
    Compare
    ExecuteScript
    License
End Enum

Public Enum BadBlockMarker As Integer
    Disabled = 0
    _1stByte_FirstPage = (1 << 1)
    _1stByte_SecondPage = (1 << 2)
    _1stByte_LastPage = (1 << 3)
    _6thByte_FirstPage = (1 << 4)
    _6thByte_SecondPage = (1 << 5)
End Enum

Public Enum NandMemLayout As Integer
    Separated = 1 'Main is the beginning of the page
    Segmented_4 = 2 'Main is segmented over the entire page (4 parts)
    Segmented_8 = 2 'Main is segmented over the entire page (8 parts)
End Enum

Public Enum NandMemSpeed As Integer
    _20MHz = 0
    _10MHz = 1
    _5MHz = 2
    _1MHz = 3
End Enum

Public Enum I2C_SPEED_MODE As Integer
    _50kHz = 4
    _100kHz = 1
    _400kHz = 2
    _1MHz = 3
End Enum

Public Enum FC_Peripheral
    Skyworks_Si514 = 1
    CPLD_ATF750C = 0
End Enum

Public Enum LOGIC_MODE
    NotSelected 'Default
    SPI_3V 'Standard GPIO/SPI @ 3.3V
    SPI_1V8 'Standard GPIO/SPI @ 1.8V
    QSPI_3V
    QSPI_1V8
    I2C 'I2C only mode @ 3.3V
    JTAG 'JTAG mode @ 3.3V
    NAND_1V8 'NAND mode @ 1.8V
    NAND_3V3 'NAND mode @ 3.3V
    HF_1V8 'HyperFlash @ 1.8V
    HF_3V3 'HyperFlash @ 3.3V
End Enum