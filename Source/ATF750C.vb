
Public Class ATF750C_Device
    Private COLREG_MAP() As COLREG_MAP_ENTRY
    Private MC_CONFIG(9, 6) As Boolean '10 macrocells, 7 bits each (I/O Pin 14 - 23); x,y = mc,cfg_bit; x=0 pin 14, x=9 pin 23

    Private Const Fuse_count As Integer = 14504
    Private Const Fuse_Security As Integer = 14394
    Private Const Fuse_PD As Integer = 14499
    Private Const Fuse_PK As Integer = 14500

    Private Loaded As Boolean = False

    Public SECURITY_BIT As Boolean '0=device is not secure; 1=means device will not be readable
    Public PD_BIT As Boolean 'Power-down mode; 1=enabled or 0=disabled
    Public PPK_BIT As Boolean 'Pin-keeper; 1=enabled for all pins
    Private UES_DATA(63) As Boolean '64-bits for user data (UES)

    Sub New()
        ReDim COLREG_MAP(170) '171 total

        COLREG_MAP(0) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.S00, .FuseStart = 0, .FuseEnd = 83}
        COLREG_MAP(1) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.S01, .FuseStart = 84, .FuseEnd = 167}
        COLREG_MAP(2) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.S02, .FuseStart = 168, .FuseEnd = 251}
        COLREG_MAP(3) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.S03, .FuseStart = 252, .FuseEnd = 335}
        COLREG_MAP(4) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.S10, .FuseStart = 336, .FuseEnd = 419}
        COLREG_MAP(5) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.S11, .FuseStart = 420, .FuseEnd = 503}
        COLREG_MAP(6) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.S12, .FuseStart = 504, .FuseEnd = 587}
        COLREG_MAP(7) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.S13, .FuseStart = 588, .FuseEnd = 671}
        COLREG_MAP(8) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.AR0, .FuseStart = 672, .FuseEnd = 755}
        COLREG_MAP(9) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.CK0, .FuseStart = 756, .FuseEnd = 839}
        COLREG_MAP(10) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.CK1, .FuseStart = 840, .FuseEnd = 923}
        COLREG_MAP(11) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.AR1, .FuseStart = 924, .FuseEnd = 1007}
        COLREG_MAP(12) = New COLREG_MAP_ENTRY With {.PIN_NUM = 23, .PTERM = PTERM_TYPE.OE, .FuseStart = 1008, .FuseEnd = 1091}

        COLREG_MAP(13) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S00, .FuseStart = 1092, .FuseEnd = 1175}
        COLREG_MAP(14) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S01, .FuseStart = 1176, .FuseEnd = 1259}
        COLREG_MAP(15) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S02, .FuseStart = 1260, .FuseEnd = 1343}
        COLREG_MAP(16) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S03, .FuseStart = 1344, .FuseEnd = 1427}
        COLREG_MAP(17) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S04, .FuseStart = 1428, .FuseEnd = 1511}
        COLREG_MAP(18) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S10, .FuseStart = 1512, .FuseEnd = 1595}
        COLREG_MAP(19) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S11, .FuseStart = 1596, .FuseEnd = 1679}
        COLREG_MAP(20) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S12, .FuseStart = 1680, .FuseEnd = 1763}
        COLREG_MAP(21) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S13, .FuseStart = 1764, .FuseEnd = 1847}
        COLREG_MAP(22) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.S14, .FuseStart = 1848, .FuseEnd = 1931}
        COLREG_MAP(23) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.AR0, .FuseStart = 1932, .FuseEnd = 2015}
        COLREG_MAP(24) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.CK0, .FuseStart = 2016, .FuseEnd = 2099}
        COLREG_MAP(25) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.CK1, .FuseStart = 2100, .FuseEnd = 2183}
        COLREG_MAP(26) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.AR1, .FuseStart = 2184, .FuseEnd = 2267}
        COLREG_MAP(27) = New COLREG_MAP_ENTRY With {.PIN_NUM = 22, .PTERM = PTERM_TYPE.OE, .FuseStart = 2268, .FuseEnd = 2351}

        COLREG_MAP(28) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S00, .FuseStart = 2352, .FuseEnd = 2435}
        COLREG_MAP(29) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S01, .FuseStart = 2436, .FuseEnd = 2519}
        COLREG_MAP(30) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S02, .FuseStart = 2520, .FuseEnd = 2603}
        COLREG_MAP(31) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S03, .FuseStart = 2604, .FuseEnd = 2687}
        COLREG_MAP(32) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S04, .FuseStart = 2688, .FuseEnd = 2771}
        COLREG_MAP(33) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S05, .FuseStart = 2772, .FuseEnd = 2855}
        COLREG_MAP(34) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S10, .FuseStart = 2856, .FuseEnd = 2939}
        COLREG_MAP(35) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S11, .FuseStart = 2940, .FuseEnd = 3023}
        COLREG_MAP(36) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S12, .FuseStart = 3024, .FuseEnd = 3107}
        COLREG_MAP(37) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S13, .FuseStart = 3108, .FuseEnd = 3191}
        COLREG_MAP(38) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S14, .FuseStart = 3192, .FuseEnd = 3275}
        COLREG_MAP(39) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.S15, .FuseStart = 3276, .FuseEnd = 3359}
        COLREG_MAP(40) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.AR0, .FuseStart = 3360, .FuseEnd = 3443}
        COLREG_MAP(41) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.CK0, .FuseStart = 3444, .FuseEnd = 3527}
        COLREG_MAP(42) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.CK1, .FuseStart = 3528, .FuseEnd = 3611}
        COLREG_MAP(43) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.AR1, .FuseStart = 3612, .FuseEnd = 3695}
        COLREG_MAP(44) = New COLREG_MAP_ENTRY With {.PIN_NUM = 21, .PTERM = PTERM_TYPE.OE, .FuseStart = 3696, .FuseEnd = 3779}

        COLREG_MAP(45) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S00, .FuseStart = 3780, .FuseEnd = 3863}
        COLREG_MAP(46) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S01, .FuseStart = 3864, .FuseEnd = 3947}
        COLREG_MAP(47) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S02, .FuseStart = 3948, .FuseEnd = 4031}
        COLREG_MAP(48) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S03, .FuseStart = 4032, .FuseEnd = 4115}
        COLREG_MAP(49) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S04, .FuseStart = 4116, .FuseEnd = 4199}
        COLREG_MAP(50) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S05, .FuseStart = 4200, .FuseEnd = 4283}
        COLREG_MAP(51) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S06, .FuseStart = 4284, .FuseEnd = 4367}
        COLREG_MAP(52) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S10, .FuseStart = 4368, .FuseEnd = 4451}
        COLREG_MAP(53) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S11, .FuseStart = 4452, .FuseEnd = 4535}
        COLREG_MAP(54) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S12, .FuseStart = 4536, .FuseEnd = 4619}
        COLREG_MAP(55) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S13, .FuseStart = 4620, .FuseEnd = 4703}
        COLREG_MAP(56) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S14, .FuseStart = 4704, .FuseEnd = 4787}
        COLREG_MAP(57) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S15, .FuseStart = 4788, .FuseEnd = 4871}
        COLREG_MAP(58) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.S16, .FuseStart = 4872, .FuseEnd = 4955}
        COLREG_MAP(59) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.AR0, .FuseStart = 4956, .FuseEnd = 5039}
        COLREG_MAP(60) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.CK0, .FuseStart = 5040, .FuseEnd = 5123}
        COLREG_MAP(61) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.CK1, .FuseStart = 5124, .FuseEnd = 5207}
        COLREG_MAP(62) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.AR1, .FuseStart = 5208, .FuseEnd = 5291}
        COLREG_MAP(63) = New COLREG_MAP_ENTRY With {.PIN_NUM = 20, .PTERM = PTERM_TYPE.OE, .FuseStart = 5292, .FuseEnd = 5375}

        COLREG_MAP(64) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S00, .FuseStart = 5376, .FuseEnd = 5459}
        COLREG_MAP(65) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S01, .FuseStart = 5460, .FuseEnd = 5543}
        COLREG_MAP(66) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S02, .FuseStart = 5544, .FuseEnd = 5627}
        COLREG_MAP(67) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S03, .FuseStart = 5628, .FuseEnd = 5711}
        COLREG_MAP(68) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S04, .FuseStart = 5712, .FuseEnd = 5795}
        COLREG_MAP(69) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S05, .FuseStart = 5796, .FuseEnd = 5879}
        COLREG_MAP(70) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S06, .FuseStart = 5880, .FuseEnd = 5963}
        COLREG_MAP(71) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S07, .FuseStart = 5964, .FuseEnd = 6047}
        COLREG_MAP(72) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S10, .FuseStart = 6048, .FuseEnd = 6131}
        COLREG_MAP(73) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S11, .FuseStart = 6132, .FuseEnd = 6215}
        COLREG_MAP(74) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S12, .FuseStart = 6216, .FuseEnd = 6299}
        COLREG_MAP(75) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S13, .FuseStart = 6300, .FuseEnd = 6383}
        COLREG_MAP(76) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S14, .FuseStart = 6384, .FuseEnd = 6467}
        COLREG_MAP(77) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S15, .FuseStart = 6468, .FuseEnd = 6551}
        COLREG_MAP(78) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S16, .FuseStart = 6552, .FuseEnd = 6635}
        COLREG_MAP(79) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.S17, .FuseStart = 6636, .FuseEnd = 6719}
        COLREG_MAP(80) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.AR0, .FuseStart = 6720, .FuseEnd = 6803}
        COLREG_MAP(81) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.CK0, .FuseStart = 6804, .FuseEnd = 6887}
        COLREG_MAP(82) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.CK1, .FuseStart = 6888, .FuseEnd = 6971}
        COLREG_MAP(83) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.AR1, .FuseStart = 6972, .FuseEnd = 7055}
        COLREG_MAP(84) = New COLREG_MAP_ENTRY With {.PIN_NUM = 19, .PTERM = PTERM_TYPE.OE, .FuseStart = 7056, .FuseEnd = 7139}

        COLREG_MAP(105) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S00, .FuseStart = 7140, .FuseEnd = 7223}
        COLREG_MAP(104) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S01, .FuseStart = 7224, .FuseEnd = 7307}
        COLREG_MAP(103) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S02, .FuseStart = 7308, .FuseEnd = 7391}
        COLREG_MAP(102) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S03, .FuseStart = 7392, .FuseEnd = 7475}
        COLREG_MAP(101) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S04, .FuseStart = 7476, .FuseEnd = 7559}
        COLREG_MAP(100) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S05, .FuseStart = 7560, .FuseEnd = 7643}
        COLREG_MAP(99) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S06, .FuseStart = 7644, .FuseEnd = 7727}
        COLREG_MAP(98) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S07, .FuseStart = 7728, .FuseEnd = 7811}
        COLREG_MAP(97) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S10, .FuseStart = 7812, .FuseEnd = 7895}
        COLREG_MAP(96) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S11, .FuseStart = 7896, .FuseEnd = 7979}
        COLREG_MAP(95) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S12, .FuseStart = 7980, .FuseEnd = 8063}
        COLREG_MAP(94) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S13, .FuseStart = 8064, .FuseEnd = 8147}
        COLREG_MAP(93) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S14, .FuseStart = 8148, .FuseEnd = 8231}
        COLREG_MAP(92) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S15, .FuseStart = 8232, .FuseEnd = 8315}
        COLREG_MAP(91) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S16, .FuseStart = 8316, .FuseEnd = 8399}
        COLREG_MAP(90) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.S17, .FuseStart = 8400, .FuseEnd = 8483}
        COLREG_MAP(89) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.AR0, .FuseStart = 8484, .FuseEnd = 8567}
        COLREG_MAP(88) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.CK0, .FuseStart = 8568, .FuseEnd = 8651}
        COLREG_MAP(87) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.CK1, .FuseStart = 8652, .FuseEnd = 8735}
        COLREG_MAP(86) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.AR1, .FuseStart = 8736, .FuseEnd = 8819}
        COLREG_MAP(85) = New COLREG_MAP_ENTRY With {.PIN_NUM = 18, .PTERM = PTERM_TYPE.OE, .FuseStart = 8820, .FuseEnd = 8903}

        COLREG_MAP(124) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S00, .FuseStart = 8904, .FuseEnd = 8987} 'Typo in the original documentation
        COLREG_MAP(123) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S01, .FuseStart = 8988, .FuseEnd = 9071}
        COLREG_MAP(122) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S02, .FuseStart = 9072, .FuseEnd = 9155}
        COLREG_MAP(121) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S03, .FuseStart = 9156, .FuseEnd = 9239}
        COLREG_MAP(120) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S04, .FuseStart = 9240, .FuseEnd = 9323}
        COLREG_MAP(119) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S05, .FuseStart = 9324, .FuseEnd = 9407}
        COLREG_MAP(118) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S06, .FuseStart = 9408, .FuseEnd = 9491}
        COLREG_MAP(117) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S10, .FuseStart = 9492, .FuseEnd = 9575}
        COLREG_MAP(116) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S11, .FuseStart = 9576, .FuseEnd = 9659}
        COLREG_MAP(115) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S12, .FuseStart = 9660, .FuseEnd = 9743}
        COLREG_MAP(114) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S13, .FuseStart = 9744, .FuseEnd = 9827}
        COLREG_MAP(113) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S14, .FuseStart = 9828, .FuseEnd = 9911}
        COLREG_MAP(112) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S15, .FuseStart = 9912, .FuseEnd = 9995}
        COLREG_MAP(111) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.S16, .FuseStart = 9996, .FuseEnd = 10079}
        COLREG_MAP(110) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.AR0, .FuseStart = 10080, .FuseEnd = 10163}
        COLREG_MAP(109) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.CK0, .FuseStart = 10164, .FuseEnd = 10247}
        COLREG_MAP(108) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.CK1, .FuseStart = 10248, .FuseEnd = 10331}
        COLREG_MAP(107) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.AR1, .FuseStart = 10332, .FuseEnd = 10415}
        COLREG_MAP(106) = New COLREG_MAP_ENTRY With {.PIN_NUM = 17, .PTERM = PTERM_TYPE.OE, .FuseStart = 10416, .FuseEnd = 10499}

        COLREG_MAP(141) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S00, .FuseStart = 10500, .FuseEnd = 10583}
        COLREG_MAP(140) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S01, .FuseStart = 10584, .FuseEnd = 10667}
        COLREG_MAP(139) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S02, .FuseStart = 10668, .FuseEnd = 10751}
        COLREG_MAP(138) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S03, .FuseStart = 10752, .FuseEnd = 10835}
        COLREG_MAP(137) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S04, .FuseStart = 10836, .FuseEnd = 10919}
        COLREG_MAP(136) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S05, .FuseStart = 10920, .FuseEnd = 11003}
        COLREG_MAP(135) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S10, .FuseStart = 11004, .FuseEnd = 11087}
        COLREG_MAP(134) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S11, .FuseStart = 11088, .FuseEnd = 11171}
        COLREG_MAP(133) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S12, .FuseStart = 11172, .FuseEnd = 11255}
        COLREG_MAP(132) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S13, .FuseStart = 11256, .FuseEnd = 11339}
        COLREG_MAP(131) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S14, .FuseStart = 11340, .FuseEnd = 11423}
        COLREG_MAP(130) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.S15, .FuseStart = 11424, .FuseEnd = 11507}
        COLREG_MAP(129) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.AR0, .FuseStart = 11508, .FuseEnd = 11591}
        COLREG_MAP(128) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.CK0, .FuseStart = 11592, .FuseEnd = 11675}
        COLREG_MAP(127) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.CK1, .FuseStart = 11676, .FuseEnd = 11759}
        COLREG_MAP(126) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.AR1, .FuseStart = 11760, .FuseEnd = 11843}
        COLREG_MAP(125) = New COLREG_MAP_ENTRY With {.PIN_NUM = 16, .PTERM = PTERM_TYPE.OE, .FuseStart = 11844, .FuseEnd = 11927}

        COLREG_MAP(156) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S00, .FuseStart = 11928, .FuseEnd = 12011}
        COLREG_MAP(155) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S01, .FuseStart = 12012, .FuseEnd = 12095}
        COLREG_MAP(154) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S02, .FuseStart = 12096, .FuseEnd = 12179}
        COLREG_MAP(153) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S03, .FuseStart = 12180, .FuseEnd = 12263}
        COLREG_MAP(152) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S04, .FuseStart = 12264, .FuseEnd = 12347}
        COLREG_MAP(151) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S10, .FuseStart = 12348, .FuseEnd = 12431}
        COLREG_MAP(150) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S11, .FuseStart = 12432, .FuseEnd = 12515}
        COLREG_MAP(149) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S12, .FuseStart = 12516, .FuseEnd = 12599}
        COLREG_MAP(148) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S13, .FuseStart = 12600, .FuseEnd = 12683}
        COLREG_MAP(147) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.S14, .FuseStart = 12684, .FuseEnd = 12767}
        COLREG_MAP(146) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.AR0, .FuseStart = 12768, .FuseEnd = 12851}
        COLREG_MAP(145) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.CK0, .FuseStart = 12852, .FuseEnd = 12935}
        COLREG_MAP(144) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.CK1, .FuseStart = 12936, .FuseEnd = 13019}
        COLREG_MAP(143) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.AR1, .FuseStart = 13020, .FuseEnd = 13103}
        COLREG_MAP(142) = New COLREG_MAP_ENTRY With {.PIN_NUM = 15, .PTERM = PTERM_TYPE.OE, .FuseStart = 13104, .FuseEnd = 13187}

        COLREG_MAP(169) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.S00, .FuseStart = 13188, .FuseEnd = 13271}
        COLREG_MAP(168) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.S01, .FuseStart = 13272, .FuseEnd = 13355}
        COLREG_MAP(167) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.S02, .FuseStart = 13356, .FuseEnd = 13439}
        COLREG_MAP(166) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.S03, .FuseStart = 13440, .FuseEnd = 13523}
        COLREG_MAP(165) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.S10, .FuseStart = 13524, .FuseEnd = 13607}
        COLREG_MAP(164) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.S11, .FuseStart = 13608, .FuseEnd = 13691}
        COLREG_MAP(163) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.S12, .FuseStart = 13692, .FuseEnd = 13775}
        COLREG_MAP(162) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.S13, .FuseStart = 13776, .FuseEnd = 13859}
        COLREG_MAP(161) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.AR0, .FuseStart = 13860, .FuseEnd = 13943}
        COLREG_MAP(160) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.CK0, .FuseStart = 13944, .FuseEnd = 14027}
        COLREG_MAP(159) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.CK1, .FuseStart = 14028, .FuseEnd = 14111}
        COLREG_MAP(158) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.AR1, .FuseStart = 14112, .FuseEnd = 14195}
        COLREG_MAP(157) = New COLREG_MAP_ENTRY With {.PIN_NUM = 14, .PTERM = PTERM_TYPE.OE, .FuseStart = 14196, .FuseEnd = 14279}

        COLREG_MAP(170) = New COLREG_MAP_ENTRY With {.PIN_NUM = 0, .PTERM = PTERM_TYPE.SP, .FuseStart = 14280, .FuseEnd = 14363} 'Synchronous Preset values

    End Sub
    'Inputs an array of fuses parsed from the .JED file and puts into the correct matrix
    Public Function LoadJedecFuses(fuse_data() As Boolean) As Boolean
        Me.Loaded = False
        If (Not fuse_data.Length = Fuse_count) Then Return False
        For colreg_bit = 0 To COLREG_MAP.Length - 1
            Dim row_count = (COLREG_MAP(colreg_bit).FuseEnd - COLREG_MAP(colreg_bit).FuseStart) + 1 '84
            ReDim COLREG_MAP(colreg_bit).FuseData(row_count - 1)
            Array.Copy(fuse_data, COLREG_MAP(colreg_bit).FuseStart, COLREG_MAP(colreg_bit).FuseData, 0, row_count)
        Next

        'See ATF750C_CFG_BIT Enum for S0..S6 config descriptions

        MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S0) = fuse_data(14391)
        MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S1) = fuse_data(14392)
        MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S2) = fuse_data(14393)
        MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S3) = fuse_data(14431)
        MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S4) = fuse_data(14432)
        MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S5) = fuse_data(14433)
        MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S6) = fuse_data(14434)

        MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S0) = fuse_data(14388)
        MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S1) = fuse_data(14389)
        MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S2) = fuse_data(14390)
        MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S3) = fuse_data(14427)
        MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S4) = fuse_data(14428)
        MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S5) = fuse_data(14429)
        MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S6) = fuse_data(14430)

        MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S0) = fuse_data(14385)
        MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S1) = fuse_data(14386)
        MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S2) = fuse_data(14387)
        MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S3) = fuse_data(14423)
        MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S4) = fuse_data(14424)
        MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S5) = fuse_data(14425)
        MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S6) = fuse_data(14426)

        MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S0) = fuse_data(14382)
        MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S1) = fuse_data(14383)
        MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S2) = fuse_data(14384)
        MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S3) = fuse_data(14419)
        MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S4) = fuse_data(14420)
        MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S5) = fuse_data(14421)
        MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S6) = fuse_data(14422)

        MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S0) = fuse_data(14379)
        MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S1) = fuse_data(14380)
        MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S2) = fuse_data(14381)
        MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S3) = fuse_data(14415)
        MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S4) = fuse_data(14416)
        MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S5) = fuse_data(14417)
        MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S6) = fuse_data(14418)

        MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S0) = fuse_data(14376)
        MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S1) = fuse_data(14377)
        MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S2) = fuse_data(14378)
        MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S3) = fuse_data(14411)
        MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S4) = fuse_data(14412)
        MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S5) = fuse_data(14413)
        MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S6) = fuse_data(14414)

        MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S0) = fuse_data(14373)
        MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S1) = fuse_data(14374)
        MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S2) = fuse_data(14375)
        MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S3) = fuse_data(14407)
        MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S4) = fuse_data(14408)
        MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S5) = fuse_data(14409)
        MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S6) = fuse_data(14410)

        MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S0) = fuse_data(14370)
        MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S1) = fuse_data(14371)
        MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S2) = fuse_data(14372)
        MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S3) = fuse_data(14403)
        MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S4) = fuse_data(14404)
        MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S5) = fuse_data(14405)
        MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S6) = fuse_data(14406)

        MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S0) = fuse_data(14367)
        MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S1) = fuse_data(14368)
        MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S2) = fuse_data(14369)
        MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S3) = fuse_data(14399)
        MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S4) = fuse_data(14400)
        MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S5) = fuse_data(14401)
        MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S6) = fuse_data(14402)

        MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S0) = fuse_data(14364)
        MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S1) = fuse_data(14365)
        MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S2) = fuse_data(14366)
        MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S3) = fuse_data(14395)
        MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S4) = fuse_data(14396)
        MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S5) = fuse_data(14397)
        MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S6) = fuse_data(14398)

        SECURITY_BIT = fuse_data(Fuse_Security)

        Dim index As Integer = 0
        For colreg_bit = 14435 To 14498 'UES Row (64 bits for user data)
            UES_DATA(index) = fuse_data(colreg_bit)
            index += 1
        Next
        PD_BIT = fuse_data(Fuse_PD)
        PPK_BIT = fuse_data(Fuse_PK)
        Me.Loaded = True
        Return True
    End Function

    Private Structure COLREG_MAP_ENTRY
        Dim PIN_NUM As Integer
        Dim PTERM As PTERM_TYPE
        Dim FuseStart As Integer
        Dim FuseEnd As Integer
        Dim FuseData() As Boolean
    End Structure

    Private Enum PTERM_TYPE
        S00
        S01
        S02
        S03
        S04
        S05
        S06
        S07
        S08
        S09
        S10
        S11
        S12
        S13
        S14
        S15
        S16
        S17
        AR0 'Asynchronous Reset Q0
        AR1 'Asynchronous Reset Q1
        CK0 'Clock Q0
        CK1 'Clock Q1
        OE 'Output Enable
        SP 'Synchronous Preset
    End Enum
    'Generates a bitstream file that can be programmed into the device
    Public Function GenerateBitFile() As Byte()
        Dim MC_Count = 10
        Dim S_Bits = 7
        Dim fuse_data(Fuse_count - 1) As Boolean
        Dim bit_index As Integer = 0
        For colreg_bit = 0 To COLREG_MAP.Length - 1
            Dim fuse_bits = COLREG_MAP(colreg_bit).FuseData
            Array.Copy(fuse_bits, 0, fuse_data, bit_index, fuse_bits.Length)
            bit_index += fuse_bits.Length
        Next

        fuse_data(14391) = MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S0)
        fuse_data(14392) = MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S1)
        fuse_data(14393) = MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S2)
        fuse_data(14431) = MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S3)
        fuse_data(14432) = MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S4)
        fuse_data(14433) = MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S5)
        fuse_data(14434) = MC_CONFIG(ATF750C_PIN_IO.PIN_14, ATF750C_CFG_BIT.S6)

        fuse_data(14388) = MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S0)
        fuse_data(14389) = MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S1)
        fuse_data(14390) = MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S2)
        fuse_data(14427) = MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S3)
        fuse_data(14428) = MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S4)
        fuse_data(14429) = MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S5)
        fuse_data(14430) = MC_CONFIG(ATF750C_PIN_IO.PIN_15, ATF750C_CFG_BIT.S6)

        fuse_data(14385) = MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S0)
        fuse_data(14386) = MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S1)
        fuse_data(14387) = MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S2)
        fuse_data(14423) = MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S3)
        fuse_data(14424) = MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S4)
        fuse_data(14425) = MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S5)
        fuse_data(14426) = MC_CONFIG(ATF750C_PIN_IO.PIN_16, ATF750C_CFG_BIT.S6)

        fuse_data(14382) = MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S0)
        fuse_data(14383) = MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S1)
        fuse_data(14384) = MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S2)
        fuse_data(14419) = MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S3)
        fuse_data(14420) = MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S4)
        fuse_data(14421) = MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S5)
        fuse_data(14422) = MC_CONFIG(ATF750C_PIN_IO.PIN_17, ATF750C_CFG_BIT.S6)

        fuse_data(14379) = MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S0)
        fuse_data(14380) = MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S1)
        fuse_data(14381) = MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S2)
        fuse_data(14415) = MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S3)
        fuse_data(14416) = MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S4)
        fuse_data(14417) = MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S5)
        fuse_data(14418) = MC_CONFIG(ATF750C_PIN_IO.PIN_18, ATF750C_CFG_BIT.S6)

        fuse_data(14376) = MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S0)
        fuse_data(14377) = MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S1)
        fuse_data(14378) = MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S2)
        fuse_data(14411) = MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S3)
        fuse_data(14412) = MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S4)
        fuse_data(14413) = MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S5)
        fuse_data(14414) = MC_CONFIG(ATF750C_PIN_IO.PIN_19, ATF750C_CFG_BIT.S6)

        fuse_data(14373) = MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S0)
        fuse_data(14374) = MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S1)
        fuse_data(14375) = MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S2)
        fuse_data(14407) = MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S3)
        fuse_data(14408) = MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S4)
        fuse_data(14409) = MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S5)
        fuse_data(14410) = MC_CONFIG(ATF750C_PIN_IO.PIN_20, ATF750C_CFG_BIT.S6)

        fuse_data(14370) = MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S0)
        fuse_data(14371) = MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S1)
        fuse_data(14372) = MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S2)
        fuse_data(14403) = MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S3)
        fuse_data(14404) = MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S4)
        fuse_data(14405) = MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S5)
        fuse_data(14406) = MC_CONFIG(ATF750C_PIN_IO.PIN_21, ATF750C_CFG_BIT.S6)

        fuse_data(14367) = MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S0)
        fuse_data(14368) = MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S1)
        fuse_data(14369) = MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S2)
        fuse_data(14399) = MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S3)
        fuse_data(14400) = MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S4)
        fuse_data(14401) = MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S5)
        fuse_data(14402) = MC_CONFIG(ATF750C_PIN_IO.PIN_22, ATF750C_CFG_BIT.S6)

        fuse_data(14364) = MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S0)
        fuse_data(14365) = MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S1)
        fuse_data(14366) = MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S2)
        fuse_data(14395) = MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S3)
        fuse_data(14396) = MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S4)
        fuse_data(14397) = MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S5)
        fuse_data(14398) = MC_CONFIG(ATF750C_PIN_IO.PIN_23, ATF750C_CFG_BIT.S6)

        fuse_data(Fuse_Security) = SECURITY_BIT

        Dim index As Integer = 0
        For colreg_bit = 14435 To 14498 'UES Row (64 bits for user data)
            fuse_data(colreg_bit) = UES_DATA(index)
            index += 1
        Next
        fuse_data(Fuse_PD) = PD_BIT
        fuse_data(Fuse_PK) = PPK_BIT
        Return BoolToBytes(fuse_data)
    End Function

    Private Function BoolToBytes(input() As Boolean) As Byte()
        Dim data_size As Integer = CInt(Math.Ceiling(input.Length / 8))
        Dim total_bytes(data_size - 1) As Byte
        Dim bit_counter As Integer = 0
        Dim ptr As Integer = 0
        For Each bit In input
            If bit Then
                total_bytes(ptr) = CByte(total_bytes(ptr) Or (1 << bit_counter))
            End If
            bit_counter += 1
            If bit_counter = 8 Then
                bit_counter = 0
                ptr += 1
            End If
        Next
        Return total_bytes
    End Function
    'Returns the S0..6 [7-bits] associated with the specified I/O
    Public Function GetConfig(output_index As ATF750C_PIN_IO) As Boolean()
        If Not Me.Loaded Then Return Nothing
        Dim cfg(6) As Boolean
        For i = 0 To 6
            cfg(i) = MC_CONFIG(output_index, i)
        Next
        Return cfg
    End Function

End Class

Public Enum ATF750C_PIN_INPUT
    PIN_1 = 0 'Also CLK (CKMUX can only be assigned this pin)
    PIN_2 = 1
    PIN_3 = 2
    PIN_4 = 3 'Also PD (If Power Down feature is used)
    PIN_5 = 4
    PIN_6 = 5
    PIN_7 = 6
    PIN_8 = 7
    PIN_9 = 8
    PIN_10 = 9
    PIN_11 = 10
    PIN_13 = 11
End Enum

Public Enum ATF750C_PIN_IO
    PIN_14 = 0 'PINNODE 25 = Q1
    PIN_15 = 1 'PINNODE 26 = Q1
    PIN_16 = 2 'PINNODE 27 = Q1
    PIN_17 = 3 'PINNODE 28 = Q1
    PIN_18 = 4 'PINNODE 29 = Q1
    PIN_19 = 5 'PINNODE 30 = Q1
    PIN_20 = 6 'PINNODE 31 = Q1
    PIN_21 = 7 'PINNODE 32 = Q1
    PIN_22 = 8 'PINNODE 33 = Q1
    PIN_23 = 9 'PINNODE 34 = Q1
End Enum

Public Enum ATF750C_CFG_BIT
    S0 = 0 'Select output (0=Registered; 1=Combinational)
    S1 = 1 'Select terms (0=Combined; 1=Separate)
    S2 = 2 'Output option (0=Inverted; 1=Non-Inverted) [Note: !X = 'b'0; will set bit to 0 and output HIGH]
    S3 = 3 'CKMUX (Q0); 0=Async Clock; 1=Sync clock [Note: X.CKMUX = CLK (Pin 1)]
    S4 = 4 'CKMUX (Q1); 0=Async Clock; 1=Sync clock [Note: X.CKMUX = CLK (Pin 1)]
    S5 = 5 'Flip-Flop Type (Q0); 0=D; 1=T
    S6 = 6 'Flip-Flop Type (Q1); 0=D; 1=T
End Enum
