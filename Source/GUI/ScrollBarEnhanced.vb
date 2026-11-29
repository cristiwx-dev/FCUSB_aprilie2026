Imports System.ComponentModel
Imports System.Windows.Forms.VisualStyles
Imports System.Runtime.InteropServices
Imports System.Windows.Input

Namespace EC_Controls

    <RefreshProperties(RefreshProperties.All)>
    Public Class ScrollBarEnhanced : Inherits UserControl
        Private MouseUpDownStatus As MouseButtonState = MouseButtonState.Released
        Private MouseScrollBarArea As EnhancedScrollBarMouseLocation = EnhancedScrollBarMouseLocation.OutsideScrollBar
        Private MouseActivePointPoint As Point
        Private MouseRelativeYFromThumbTop As Integer = 0
        Private HotValue As Decimal = -1
        Private PreviousValue As Decimal = -1
        Private m_Minimum As Decimal = 0
        Private m_Maximum As Decimal = 100
        Private m_Value As Decimal = 0
        Private m_disposed As Boolean
        Private timerMouseDownRepeater As Timer
        Private m_Orientation As Orientation = Orientation.Vertical
        Private m_MouseDownArgs As Windows.Forms.MouseEventArgs = Nothing

        Public Shadows Event MouseClick As EventHandler(Of EnhancedMouseEventArgs)
        Public Shadows Event MouseMove As EventHandler(Of EnhancedMouseEventArgs)
        Public Event OrientationChanged As EventHandler
        Public Event OrientationChanging As EventHandler(Of CancelEventArgs)
        Public Shadows Event Scroll As EventHandler(Of EnhancedScrollEventArgs)
        Public Event ValueChanged As EventHandler

        Public Sub New()
            InitializeComponent()
            SetStyle(ControlStyles.ResizeRedraw, True)
            SetStyle(ControlStyles.AllPaintingInWmPaint, True)
            SetStyle(ControlStyles.DoubleBuffer, True)
            InitialDelay = 400
            RepeatRate = 62
            LargeChange = 10
            SmallChange = 1
            AddHandler timerMouseDownRepeater.Tick, New EventHandler(AddressOf timerMouseDownRepeater_Tick)
            Dock = DockStyle.None
            Me.ClientSize = New Size(SystemInformation.VerticalScrollBarWidth, Me.ClientSize.Height)
            Me.Width = SystemInformation.VerticalScrollBarWidth
            Orientation = Orientation.Vertical
        End Sub

        Private Sub timerMouseDownRepeater_Tick(sender As Object, e As EventArgs)
            MyBase.OnMouseDown(m_MouseDownArgs)
            DoMouseDown(m_MouseDownArgs)
            If timerMouseDownRepeater.Enabled Then
                timerMouseDownRepeater.Interval = RepeatRate
            Else
                timerMouseDownRepeater.Interval = InitialDelay
            End If

            If MouseScrollBarArea <> EnhancedScrollBarMouseLocation.Thumb Then
                timerMouseDownRepeater.Enabled = True
            Else
                timerMouseDownRepeater.Enabled = False
            End If
        End Sub

        Private components As IContainer

        Private Sub InitializeComponent()
            Me.components = New System.ComponentModel.Container()
            Me.timerMouseDownRepeater = New System.Windows.Forms.Timer(Me.components)
            Me.Name = "ScrollBarEnhanced"
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If Not m_disposed Then
                If disposing Then
                    If components IsNot Nothing Then
                        components.Dispose()
                    End If
                End If
                m_disposed = True
                MyBase.Dispose()
            End If
        End Sub

        <Browsable(False), EditorBrowsable(EditorBrowsableState.Never)>
        Public Overloads Property BackColor As Color

        <EditorBrowsable(EditorBrowsableState.Always), Browsable(True), DefaultValue(400), Category("Enhanced")>
        <Description("Delay in milliseconds to start autorepeat behavior when mouse is pressed down and hold.")>
        Public Property InitialDelay As Integer
        <EditorBrowsable(EditorBrowsableState.Always), Browsable(True), DefaultValue(10), Category("Enhanced")>
        <Description("Large scrollbar change.")>
        Public Property LargeChange As Decimal

        <EditorBrowsable(EditorBrowsableState.Always), Browsable(True), DefaultValue(100), Category("Enhanced")>
        <Description("Maximum scrollbar value.")>
        Public Property Maximum As Decimal
            Get
                Return m_Maximum
            End Get
            Set(value As Decimal)
                If value < Minimum Then Throw New ArgumentException("Minimum has to be less or equal Maximum", "Minimum")
                Dim rangeTestValue As Decimal = value - Minimum
                m_Maximum = value
                Invalidate()
            End Set
        End Property

        <EditorBrowsable(EditorBrowsableState.Always), Browsable(True), DefaultValue(0), Category("Enhanced")>
        <Description("Minimum scrollbar value.")>
        Public Property Minimum As Decimal
            Get
                Return m_Minimum
            End Get
            Set(value As Decimal)
                If Maximum < value Then Throw New ArgumentException("Minimum has to be less or equal Maximum", "Minimum")
                Dim rangeTestValue As Decimal = Maximum - value
                m_Minimum = value
                Invalidate()
            End Set
        End Property

        <EditorBrowsable(EditorBrowsableState.Always), Browsable(True), DefaultValue(Orientation.Vertical), Category("Enhanced")>
        <Description("ScrollBar orientation.")>
        Public Property Orientation As Orientation
            Set(value As Orientation)
                If OrientationChangingEvent IsNot Nothing Then
                    Dim ea As CancelEventArgs = New CancelEventArgs(False)
                    RaiseEvent OrientationChanging(Me, ea)
                    If ea.Cancel Then Exit Property
                End If
                If (Not m_Orientation = value) Then
                    m_Orientation = value
                    Dim tmpWidth As Integer = Me.Width
                    Me.Width = Me.Height
                    Me.Height = tmpWidth
                    If Orientation = Orientation.Vertical Then
                        MyBase.MinimumSize = New Size(0, 2 * SystemInformation.VerticalScrollBarArrowHeight + ThumbLength)
                        Select Case Me.Dock
                            Case DockStyle.Bottom
                                Dock = DockStyle.Right
                            Case DockStyle.Top
                                Dock = DockStyle.Left
                        End Select
                    Else
                        MyBase.MinimumSize = New Size(2 * SystemInformation.HorizontalScrollBarArrowWidth + ThumbLength, 0)

                        Select Case Me.Dock
                            Case DockStyle.Right
                                Dock = DockStyle.Bottom
                            Case DockStyle.Left
                                Dock = DockStyle.Top
                        End Select
                    End If
                    RaiseEvent OrientationChanged(Me, EventArgs.Empty)
                End If
            End Set
            Get
                Return m_Orientation
            End Get
        End Property

        <EditorBrowsable(EditorBrowsableState.Always), Browsable(True), DefaultValue(62), Category("Enhanced")>
        <Description("Delay in milliseconds between autorepeat MouseDown events when mouse is pressed down and hold.")>
        Public Property RepeatRate As Integer
        <EditorBrowsable(EditorBrowsableState.Always), Browsable(True), DefaultValue(1), Category("Enhanced")>
        <Description("Small change.")>
        Public Property SmallChange As Decimal

        <EditorBrowsable(EditorBrowsableState.Always), Browsable(True), DefaultValue(0), Category("Enhanced")>
        <Description("Value")>
        Public Property Value As Decimal
            Get
                Return m_Value
            End Get
            Set(value As Decimal)
                If value < Minimum Then
                    m_Value = Minimum
                ElseIf value > Maximum Then
                    m_Value = Maximum
                Else
                    m_Value = value
                End If
                OnValueChanged()
                Invalidate()
            End Set
        End Property

        Protected Overrides Sub OnMouseDown(e As Windows.Forms.MouseEventArgs)
            m_MouseDownArgs = e
            MouseUpDownStatus = MouseButtonState.Pressed
            timerMouseDownRepeater.Enabled = False
            timerMouseDownRepeater_Tick(Nothing, EventArgs.Empty)
        End Sub

        Private Sub DoMouseDown(e As Windows.Forms.MouseEventArgs)
            If Orientation = Orientation.Vertical Then
                MouseScrollBarArea = MouseLocation(e.Y, MouseRelativeYFromThumbTop)
            Else
                MouseScrollBarArea = MouseLocation(e.X, MouseRelativeYFromThumbTop)
            End If

            MouseActivePointPoint = e.Location
            Dim NewValue As Decimal = Value
            Dim et As ScrollEventType

            Select Case MouseScrollBarArea
                Case EnhancedScrollBarMouseLocation.BottomOrRightArrow, EnhancedScrollBarMouseLocation.BottomOrRightTrack
                    If MouseScrollBarArea = EnhancedScrollBarMouseLocation.BottomOrRightArrow Then
                        NewValue += SmallChange
                        et = ScrollEventType.SmallIncrement
                    Else
                        NewValue += LargeChange
                        et = ScrollEventType.LargeIncrement
                    End If

                    If NewValue >= Maximum Then
                        NewValue = Maximum
                        et = ScrollEventType.Last
                    End If
                    OnScroll(NewValue, Value, et)
                Case EnhancedScrollBarMouseLocation.Thumb
                    OnScroll(Value, Value, ScrollEventType.ThumbTrack)
                Case EnhancedScrollBarMouseLocation.TopOrLeftArrow, EnhancedScrollBarMouseLocation.TopOrLeftTrack
                    If MouseScrollBarArea = EnhancedScrollBarMouseLocation.TopOrLeftArrow Then
                        NewValue -= SmallChange
                        et = ScrollEventType.SmallDecrement
                    Else
                        NewValue -= LargeChange
                        et = ScrollEventType.LargeIncrement
                    End If
                    If (NewValue <= Minimum) Then
                        NewValue = Minimum
                        et = ScrollEventType.First
                    End If
                    OnScroll(NewValue, Value, et)
            End Select

            Value = NewValue
            Invalidate()
        End Sub

        Protected Overrides Sub OnMouseWheel(e As Windows.Forms.MouseEventArgs)
            Dim ScrollStep As Integer = e.Delta \ Mouse.MouseWheelDeltaForOneLine
            Dim NewValue As Decimal = Value - SmallChange * ScrollStep
            If NewValue < Value Then
                OnScroll(NewValue, Value, ScrollEventType.SmallDecrement)
            Else
                OnScroll(NewValue, Value, ScrollEventType.SmallIncrement)
            End If
            Value = NewValue
            OnScroll(Value, Value, ScrollEventType.EndScroll)
            MyBase.OnMouseWheel(e)
        End Sub

        Protected Overrides Sub OnMouseClick(e As Windows.Forms.MouseEventArgs)
            MyBase.OnMouseClick(e)
            OnMouseClick(e, Value)
        End Sub

        Protected Overrides Sub OnMouseMove(e As Windows.Forms.MouseEventArgs)
            MyBase.OnMouseMove(e)

            If (MouseUpDownStatus = MouseButtonState.Pressed) AndAlso (MouseScrollBarArea = EnhancedScrollBarMouseLocation.Thumb) Then
                Dim NewValue As Decimal

                If Orientation = Orientation.Vertical Then
                    NewValue = ThumbTopPosition2Value(e.Y - MouseRelativeYFromThumbTop)
                Else
                    NewValue = ThumbTopPosition2Value(e.X - MouseRelativeYFromThumbTop)
                End If

                If NewValue < Minimum Then NewValue = Minimum
                If NewValue > Maximum Then NewValue = Maximum
                OnScroll(NewValue, Value, ScrollEventType.ThumbTrack)
                Value = NewValue
                Me.Invalidate()
            Else
                Dim oldLocation As EnhancedScrollBarMouseLocation = MouseScrollBarArea
                Dim tmpInt As Integer
                Dim newLocation As EnhancedScrollBarMouseLocation
                Dim TrackPosition As Integer

                If Orientation = Orientation.Vertical Then
                    newLocation = MouseLocation(e.Y, tmpInt)
                    TrackPosition = e.Y - SystemInformation.VerticalScrollBarArrowHeight

                    Select Case newLocation
                        Case EnhancedScrollBarMouseLocation.TopOrLeftArrow
                            TrackPosition = 0
                        Case EnhancedScrollBarMouseLocation.BottomOrRightArrow
                            TrackPosition = ClientSize.Height - 2 * SystemInformation.VerticalScrollBarArrowHeight
                    End Select
                Else
                    newLocation = MouseLocation(e.X, tmpInt)
                    TrackPosition = e.X - SystemInformation.VerticalScrollBarArrowHeight

                    Select Case newLocation
                        Case EnhancedScrollBarMouseLocation.TopOrLeftArrow
                            TrackPosition = 0
                        Case EnhancedScrollBarMouseLocation.BottomOrRightArrow
                            TrackPosition = ClientSize.Width - 2 * SystemInformation.HorizontalScrollBarArrowWidth
                    End Select
                End If

                HotValue = (Maximum - Minimum) * (CDec(TrackPosition) / TrackLength) + Minimum
                MouseScrollBarArea = newLocation

                If (TrackPosition < 0) OrElse (TrackPosition > TrackLength) Then
                Else
                    OnMouseMove(e, HotValue)
                    If oldLocation <> MouseScrollBarArea Then Me.Invalidate()
                End If
            End If
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MouseUpDownStatus = MouseButtonState.Released
            MouseScrollBarArea = EnhancedScrollBarMouseLocation.OutsideScrollBar
            timerMouseDownRepeater.Enabled = False
            MyBase.OnMouseLeave(e)
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnMouseUp(e As Windows.Forms.MouseEventArgs)
            MyBase.OnMouseUp(e)
            timerMouseDownRepeater.Enabled = False
            MouseUpDownStatus = MouseButtonState.Released
            Select Case MouseScrollBarArea
                Case EnhancedScrollBarMouseLocation.BottomOrRightArrow, EnhancedScrollBarMouseLocation.TopOrLeftArrow, EnhancedScrollBarMouseLocation.BottomOrRightTrack, EnhancedScrollBarMouseLocation.TopOrLeftTrack
                    OnScroll(Value, Value, ScrollEventType.EndScroll)
                Case EnhancedScrollBarMouseLocation.Thumb
                    OnScroll(Value, Value, ScrollEventType.ThumbPosition)
                    OnScroll(Value, Value, ScrollEventType.EndScroll)
            End Select
            Invalidate()
        End Sub

        Private Sub OnValueChanged()
            If ValueChangedEvent IsNot Nothing AndAlso (Me.Value <> PreviousValue) Then
                PreviousValue = Me.Value
                RaiseEvent ValueChanged(Me, New EventArgs())
            End If
        End Sub

        Private Overloads Sub OnMouseClick(mouseArgs As Windows.Forms.MouseEventArgs, Value As Decimal)
            If MouseClickEvent IsNot Nothing Then
                Dim e As EnhancedMouseEventArgs = New EnhancedMouseEventArgs(HotValue, mouseArgs, MouseScrollBarArea)
                RaiseEvent MouseClick(Me, e)
            End If
        End Sub

        Private Overloads Sub OnMouseMove(ea As Windows.Forms.MouseEventArgs, HotValue As Decimal)
            If MouseMoveEvent IsNot Nothing Then
                Dim e As EnhancedMouseEventArgs = New EnhancedMouseEventArgs(HotValue, ea, MouseScrollBarArea)
                RaiseEvent MouseMove(Me, e)
            End If
        End Sub

        Private Overloads Sub OnScroll(newVal As Decimal, oldVal As Decimal, scrollEventType As ScrollEventType)
            If ScrollEvent IsNot Nothing Then
                Dim ScrollOrientation As ScrollOrientation
                If Orientation = Orientation.Horizontal Then
                    ScrollOrientation = ScrollOrientation.HorizontalScroll
                Else
                    ScrollOrientation = ScrollOrientation.VerticalScroll
                End If
                newVal = Math.Max(Math.Min(Maximum, newVal), Minimum)
                Dim ea As EnhancedScrollEventArgs = New EnhancedScrollEventArgs(oldVal, newVal, scrollEventType, ScrollOrientation)
                RaiseEvent Scroll(Me, ea)
            End If
        End Sub

        Private Function ArrowLegth() As Integer
            Return If(Orientation = Orientation.Vertical, SystemInformation.VerticalScrollBarArrowHeight, SystemInformation.HorizontalScrollBarArrowWidth)
        End Function

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim rec As Rectangle
            Dim state As ScrollBarState = GetScrollBarAreaState(EnhancedScrollBarMouseLocation.TopOrLeftArrow)

            If Orientation = Orientation.Vertical Then
                rec = New Rectangle(0, 0, ClientSize.Width, ArrowLegth())

                Select Case state
                    Case ScrollBarState.Disabled
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.UpDisabled)
                    Case ScrollBarState.Pressed
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.UpPressed)
                    Case ScrollBarState.Normal
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.UpNormal)
                    Case ScrollBarState.Hot
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.UpHot)
                End Select
            Else
                rec = New Rectangle(0, 0, ArrowLegth(), ClientSize.Height)

                Select Case state
                    Case ScrollBarState.Disabled
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.LeftDisabled)
                    Case ScrollBarState.Pressed
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.LeftPressed)
                    Case ScrollBarState.Normal
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.LeftNormal)
                    Case ScrollBarState.Hot
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.LeftHot)
                End Select
            End If

            Dim ThumbPos As Integer = Value2ThumbTopPosition(Value)
            state = GetScrollBarAreaState(EnhancedScrollBarMouseLocation.TopOrLeftTrack)

            If Orientation = Orientation.Vertical Then
                rec = New Rectangle(0, ArrowLegth() + 1, ClientSize.Width, ThumbPos - ArrowLegth())
                ScrollBarRenderer.DrawUpperVerticalTrack(e.Graphics, rec, state)
            Else
                rec = New Rectangle(ArrowLegth() + 1, 0, ThumbPos - ArrowLegth(), ClientSize.Height)
                ScrollBarRenderer.DrawLeftHorizontalTrack(e.Graphics, rec, state)
            End If

            Dim nThumbLength As Integer = ThumbLength
            DrawThumb(e.Graphics, nThumbLength, ThumbPos)
            state = GetScrollBarAreaState(EnhancedScrollBarMouseLocation.BottomOrRightTrack)

            If Orientation = Orientation.Vertical Then
                rec = New Rectangle(0, ThumbPos + nThumbLength, ClientSize.Width, TrackLength + ArrowLegth() - (ThumbPos + nThumbLength))
                ScrollBarRenderer.DrawLowerVerticalTrack(e.Graphics, rec, state)
            Else
                rec = New Rectangle(ThumbPos + nThumbLength, 0, TrackLength + ArrowLegth() - (ThumbPos + nThumbLength), ClientSize.Height)
                ScrollBarRenderer.DrawRightHorizontalTrack(e.Graphics, rec, state)
            End If

            state = GetScrollBarAreaState(EnhancedScrollBarMouseLocation.BottomOrRightArrow)

            If Orientation = Orientation.Vertical Then
                rec = New Rectangle(0, ClientSize.Height - ArrowLegth(), ClientSize.Width, ArrowLegth())

                Select Case state
                    Case ScrollBarState.Disabled
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.DownDisabled)
                    Case ScrollBarState.Pressed
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.DownPressed)
                    Case ScrollBarState.Normal
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.DownNormal)
                    Case ScrollBarState.Hot
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.DownHot)
                End Select
            Else
                rec = New Rectangle(ClientSize.Width - ArrowLegth(), 0, ArrowLegth(), ClientSize.Height)

                Select Case state
                    Case ScrollBarState.Disabled
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.RightDisabled)
                    Case ScrollBarState.Pressed
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.RightPressed)
                    Case ScrollBarState.Normal
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.RightNormal)
                    Case ScrollBarState.Hot
                        ScrollBarRenderer.DrawArrowButton(e.Graphics, rec, ScrollBarArrowButtonState.RightHot)
                End Select
            End If

            DrawThumb(e.Graphics, nThumbLength, ThumbPos)
        End Sub

        Private Sub DrawThumb(graphics As Graphics, thumbLength As Integer, thumbPosition As Integer)
            Dim state As ScrollBarState = GetScrollBarAreaState(EnhancedScrollBarMouseLocation.Thumb)
            Dim rec As Rectangle
            If Orientation = Orientation.Vertical Then
                rec = New Rectangle(0, thumbPosition, ClientSize.Width, thumbLength)
                ScrollBarRenderer.DrawVerticalThumb(graphics, rec, state)
                If thumbLength >= SystemInformation.VerticalScrollBarThumbHeight Then ScrollBarRenderer.DrawVerticalThumbGrip(graphics, rec, ScrollBarState.Normal)
            Else
                rec = New Rectangle(thumbPosition, 0, thumbLength, ClientSize.Height)
                ScrollBarRenderer.DrawHorizontalThumb(graphics, rec, state)
                If thumbLength >= SystemInformation.HorizontalScrollBarThumbWidth Then ScrollBarRenderer.DrawHorizontalThumbGrip(graphics, rec, ScrollBarState.Normal)
            End If
        End Sub

        Private Function GetScrollBarAreaState(mouseHotLocation As EnhancedScrollBarMouseLocation) As ScrollBarState
            If Me.Enabled Then
                If MouseScrollBarArea = mouseHotLocation Then
                    Return If(MouseUpDownStatus = MouseButtonState.Pressed, ScrollBarState.Pressed, ScrollBarState.Hot)
                Else
                    Return ScrollBarState.Normal
                End If
            Else
                Return ScrollBarState.Disabled
            End If
        End Function

        Private ReadOnly Property TrackLength As Integer
            Get
                If Orientation = Orientation.Vertical Then
                    Return Me.ClientSize.Height - 2 * SystemInformation.VerticalScrollBarArrowHeight
                Else
                    Return Me.ClientSize.Width - 2 * SystemInformation.HorizontalScrollBarArrowWidth
                End If
            End Get
        End Property

        Private ReadOnly Property ThumbLength As Integer
            Get
                If Minimum = Maximum Then Return TrackLength
                Dim nThumbLength As Integer = CInt((TrackLength / (Maximum - Minimum + 1)))
                If Orientation = Orientation.Vertical Then
                    If nThumbLength < SystemInformation.VerticalScrollBarThumbHeight Then nThumbLength = SystemInformation.VerticalScrollBarThumbHeight
                Else
                    If nThumbLength < SystemInformation.HorizontalScrollBarThumbWidth Then nThumbLength = SystemInformation.HorizontalScrollBarThumbWidth
                End If
                Return nThumbLength
            End Get
        End Property

        Private Function Value2ThumbTopPosition(value As Decimal) As Integer
            If Orientation = Orientation.Vertical Then
                If Maximum = Minimum Then Return SystemInformation.VerticalScrollBarArrowHeight
                Dim ratio As Decimal = CDec((ClientSize.Height - 2 * SystemInformation.VerticalScrollBarArrowHeight - ThumbLength)) / (Maximum - Minimum)
                Return CInt(((value - Minimum) * ratio)) + SystemInformation.VerticalScrollBarArrowHeight
            Else
                If Maximum = Minimum Then Return SystemInformation.HorizontalScrollBarArrowWidth
                Dim ratio As Decimal = CDec((ClientSize.Width - 2 * SystemInformation.HorizontalScrollBarArrowWidth - ThumbLength)) / (Maximum - Minimum)
                Return CInt(((value - Minimum) * ratio)) + SystemInformation.HorizontalScrollBarArrowWidth
            End If
        End Function

        Private Function ThumbTopPosition2Value(y As Integer) As Decimal
            If Orientation = Orientation.Vertical Then
                If ClientSize.Height - 2 * SystemInformation.VerticalScrollBarArrowHeight - ThumbLength = 0 Then
                    Return 0
                Else
                    Dim ratio As Decimal = CDec(((y - SystemInformation.VerticalScrollBarArrowHeight))) / (ClientSize.Height - 2 * SystemInformation.VerticalScrollBarArrowHeight - ThumbLength)
                    Return (Maximum - Minimum) * ratio + Minimum
                End If
            Else
                If ClientSize.Width - 2 * SystemInformation.HorizontalScrollBarArrowWidth - ThumbLength = 0 Then
                    Return 0
                Else
                    Dim ratio As Decimal = CDec(((y - SystemInformation.HorizontalScrollBarArrowWidth))) / (ClientSize.Width - 2 * SystemInformation.HorizontalScrollBarArrowWidth - ThumbLength)
                    Return (Maximum - Minimum) * ratio + Minimum
                End If
            End If
        End Function

        Private Function MouseLocation(absolutePosition As Integer, <Out> ByRef relativeY As Integer) As EnhancedScrollBarMouseLocation
            If Orientation = Orientation.Vertical Then

                If absolutePosition <= SystemInformation.VerticalScrollBarArrowHeight Then
                    relativeY = absolutePosition
                    Return EnhancedScrollBarMouseLocation.TopOrLeftArrow
                ElseIf absolutePosition > ClientSize.Height - SystemInformation.VerticalScrollBarArrowHeight Then
                    relativeY = absolutePosition - ClientSize.Height + SystemInformation.VerticalScrollBarArrowHeight
                    Return EnhancedScrollBarMouseLocation.BottomOrRightArrow
                Else
                    Dim thumbTop As Integer = Value2ThumbTopPosition(Value)

                    If absolutePosition < thumbTop Then
                        relativeY = absolutePosition - SystemInformation.VerticalScrollBarArrowHeight
                        Return EnhancedScrollBarMouseLocation.TopOrLeftTrack
                    ElseIf absolutePosition < thumbTop + ThumbLength Then
                        relativeY = absolutePosition - thumbTop
                        Return EnhancedScrollBarMouseLocation.Thumb
                    Else
                        relativeY = absolutePosition - thumbTop - ThumbLength
                        Return EnhancedScrollBarMouseLocation.BottomOrRightTrack
                    End If
                End If
            Else

                If absolutePosition <= SystemInformation.HorizontalScrollBarArrowWidth Then
                    relativeY = absolutePosition
                    Return EnhancedScrollBarMouseLocation.TopOrLeftArrow
                ElseIf absolutePosition > ClientSize.Width - SystemInformation.HorizontalScrollBarArrowWidth Then
                    relativeY = absolutePosition - ClientSize.Width + SystemInformation.HorizontalScrollBarArrowWidth
                    Return EnhancedScrollBarMouseLocation.BottomOrRightArrow
                Else
                    Dim thumbTop As Integer = Value2ThumbTopPosition(Value)

                    If absolutePosition < thumbTop Then
                        relativeY = absolutePosition - SystemInformation.HorizontalScrollBarArrowWidth
                        Return EnhancedScrollBarMouseLocation.TopOrLeftTrack
                    ElseIf absolutePosition < thumbTop + ThumbLength Then
                        relativeY = absolutePosition - thumbTop
                        Return EnhancedScrollBarMouseLocation.Thumb
                    Else
                        relativeY = absolutePosition - thumbTop - ThumbLength
                        Return EnhancedScrollBarMouseLocation.BottomOrRightTrack
                    End If
                End If
            End If
        End Function

    End Class

    Public Class EnhancedScrollEventArgs : Inherits EventArgs
        Public Property OldValue As Decimal
        Public Property NewValue As Decimal
        Public Property ScrollOrientation As ScrollOrientation
        Public Property Type As ScrollEventType

        Public Sub New()
            Me.NewValue = 0
            Me.OldValue = 0
            Me.Type = ScrollEventType.EndScroll
            Me.ScrollOrientation = ScrollOrientation.VerticalScroll
        End Sub

        Public Sub New(OldValue As Decimal, NewValue As Decimal, Type As ScrollEventType, ScrollOrientation As ScrollOrientation)
            Me.NewValue = NewValue
            Me.OldValue = OldValue
            Me.Type = Type
            Me.ScrollOrientation = ScrollOrientation
        End Sub

    End Class

    Public Class EnhancedMouseEventArgs : Inherits Windows.Forms.MouseEventArgs
        Public Property Value As Decimal
        Public Property ScrollBarSection As EnhancedScrollBarMouseLocation

        Public Sub New(Value As Decimal, MouseArgs As Windows.Forms.MouseEventArgs, ScrollBarSection As EnhancedScrollBarMouseLocation)
            MyBase.New(MouseArgs.Button, MouseArgs.Clicks, MouseArgs.X, MouseArgs.Y, MouseArgs.Delta)
            Me.Value = Value
            Me.ScrollBarSection = ScrollBarSection
        End Sub

    End Class

    Public Enum EnhancedScrollBarMouseLocation
        OutsideScrollBar
        TopOrLeftArrow
        TopOrLeftTrack
        Thumb
        BottomOrRightTrack
        BottomOrRightArrow
    End Enum

End Namespace


