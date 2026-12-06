' ============================================================================
'  MyCH (My Clipboard History)  
'  SETARI: %APPDATA%\MyCH\MyCH.ini
' ============================================================================
Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Globalization
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports System.Xml
Imports Microsoft.Win32

<Assembly: AssemblyTitle("my Clipboard History")>
<Assembly: AssemblyDescription("my Clipboard History")>
<Assembly: AssemblyCompany("atisoro")>
<Assembly: AssemblyProduct(Program.AppName)>
<Assembly: AssemblyCopyright("Copyright © 2020")>
<Assembly: ComVisible(False)>
<Assembly: AssemblyVersion("1.4.0.0")>
<Assembly: AssemblyFileVersion("1.4.2026.1128")>

' ============================================================================
'  PUNCT DE INTRARE
' ============================================================================
Public Module Program

    ' Numele folosit pentru folderul de pe Desktop, jurnal, setari si pornirea cu Windows.
    Public Const AppName As String = "my Clipboard History"
    Private Declare Function SetProcessDPIAware Lib "user32.dll" () As Boolean

    <STAThread()>
    Public Sub Main()
        Dim created As Boolean = False
        Using mtx As New Mutex(True, "Local\" & AppName & ".SingleInstance", created)
            If Not created Then Return          ' ruleaza deja o instanta

            Try
                SetProcessDPIAware()            ' iconite si ferestre clare la 125% / 150% / 200%
            Catch
            End Try
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            AddHandler Application.ThreadException, AddressOf OnThreadException

            Dim f As MyCH = New MyCH()
            Try
                Application.Run(New ApplicationContext())    ' fara fereastra principala: traieste in tray
            Finally
                f.Dispose()
            End Try
        End Using
    End Sub

    Private Sub OnThreadException(sender As Object, e As System.Threading.ThreadExceptionEventArgs)
        MessageBox.Show(e.Exception.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

End Module

' ============================================================================
'  RESURSE (SVG) - viewBox 0 0 64 64
' ============================================================================
Friend NotInheritable Class Res

    Private Sub New()
    End Sub

    ' Culori cercuri: verde = activ (play), rosu = oprit (stop). Vrei invers? Schimba doar cele doua valori
    ' (iconita MyCH.ico a exe-ului se genereaza separat, din acelasi SVG).
    Public Const ColActive As String = "#059e05"
    Public Const ColPaused As String = "#ff0000"

    ' PLAY (triunghi) in cerc  = monitorizare ACTIVA
    Public Const IconPlay As String = _
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 64 64'>" & _
        "<circle cx='32' cy='32' r='30' fill='" & ColActive & "'/>" & _
        "<polygon points='25,19 25,45 46,32' fill='#fff' stroke='#fff' stroke-width='4' stroke-linejoin='round'/>" & _
        "</svg>"

    ' STOP (patrat) in cerc  = monitorizare OPRITA (pauza)
    Public Const IconStop As String = _
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 64 64'>" & _
        "<circle cx='32' cy='32' r='30' fill='" & ColPaused & "'/>" & _
        "<rect x='20' y='20' width='24' height='24' rx='3' fill='#fff'/>" & _
        "</svg>"

    ' Creion = Setari
    Public Const IconPencil As String = _
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 64 64'>" & _
        "<g transform='translate(32 32) rotate(-45) scale(1.2) translate(-31.5 -32)'>" & _
        "<rect x='50' y='25' width='10' height='14' rx='3' fill='#f06292'/>" & _
        "<rect x='45' y='25' width='5' height='14' fill='#b0bec5'/>" & _
        "<rect x='16' y='25' width='29' height='7' fill='#fdd835'/>" & _
        "<rect x='16' y='32' width='29' height='7' fill='#fbc02d'/>" & _
        "<polygon points='16,25 16,39 3,32' fill='#ffcc80'/>" & _
        "<polygon points='6.7,30 6.7,34 3,32' fill='#455a64'/>" & _
        "</g></svg>"

    ' Sul de hartie = Deschide jurnal
    Public Const IconScript As String = _
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 64 64'>" & _
        "<path d='M16 6 H42 L52 16 V46 H16 Z' fill='#e3f2fd' stroke='#1976d2' stroke-width='4' stroke-linejoin='round'/>" & _
        "<path d='M42 6 V16 H52' fill='#90caf9' stroke='#1976d2' stroke-width='4' stroke-linejoin='round'/>" & _
        "<path d='M24 24 H40 M24 32 H44 M24 40 H36' fill='none' stroke='#1976d2' stroke-width='4' stroke-linecap='round'/>" & _
        "<rect x='8' y='46' width='42' height='12' rx='6' fill='#1976d2'/>" & _
        "</svg>"

    ' Patrat rosu cu X = Iesire
    Public Const IconCancel As String = _
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 64 64'>" & _
        "<rect x='3' y='3' width='58' height='58' rx='12' fill='#e53935'/>" & _
        "<path d='M20 20 L44 44 M44 20 L20 44' fill='none' stroke='#fff' stroke-width='8' stroke-linecap='round'/>" & _
        "</svg>"

End Class

' ============================================================================
'  MINI-RANDOR SVG  (System.Drawing, fara biblioteci externe)
' ============================================================================
Friend NotInheritable Class SvgRenderer

    Private Sub New()
    End Sub

    Private Structure SvgStyle
        Public Fill As Color
        Public Stroke As Color
        Public StrokeWidth As Single
        Public Cap As LineCap
        Public Join As LineJoin
        Public EvenOdd As Boolean
        Public Opacity As Single
        Public FillOpacity As Single
        Public StrokeOpacity As Single
    End Structure

    Private Shared ReadOnly PathRx As New Regex("[MmLlHhVvCcSsQqTtAaZz]|[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?", RegexOptions.Compiled)
    Private Shared ReadOnly NumRx As New Regex("[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?", RegexOptions.Compiled)
    Private Shared ReadOnly TransformRx As New Regex("(matrix|translate|scale|rotate|skewX|skewY)\s*\(([^)]*)\)", RegexOptions.Compiled)
    Private Shared ReadOnly RgbRx As New Regex("^rgb\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\)$", RegexOptions.Compiled Or RegexOptions.IgnoreCase)

    ' ---------------------------------------------------------------- API ---
    Public Shared Function Render(svg As String, size As Integer) As Bitmap
        Dim doc As New XmlDocument()
        doc.XmlResolver = Nothing
        doc.LoadXml(svg)
        Dim root As XmlElement = doc.DocumentElement

        Dim vbX As Single = 0, vbY As Single = 0, vbW As Single = 0, vbH As Single = 0
        Dim vb As String = root.GetAttribute("viewBox")
        If vb.Length > 0 Then
            Dim nums As MatchCollection = NumRx.Matches(vb)
            If nums.Count >= 4 Then
                vbX = Num(nums(0).Value) : vbY = Num(nums(1).Value)
                vbW = Num(nums(2).Value) : vbH = Num(nums(3).Value)
            End If
        End If
        If vbW <= 0 OrElse vbH <= 0 Then
            vbW = If(root.HasAttribute("width"), Num(root.GetAttribute("width")), 64.0F)
            vbH = If(root.HasAttribute("height"), Num(root.GetAttribute("height")), vbW)
            vbX = 0 : vbY = 0
        End If

        Dim scale As Single = Math.Min(size / vbW, size / vbH)
        Dim offX As Single = (size - vbW * scale) / 2.0F - vbX * scale
        Dim offY As Single = (size - vbH * scale) / 2.0F - vbY * scale

        Dim bmp As New Bitmap(size, size, PixelFormat.Format32bppArgb)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality
            g.CompositingQuality = CompositingQuality.HighQuality
            g.Clear(Color.Transparent)

            Dim baseStyle As New SvgStyle()
            baseStyle.Fill = Color.Black
            baseStyle.Stroke = Color.Transparent
            baseStyle.StrokeWidth = 1.0F
            baseStyle.Cap = LineCap.Flat
            baseStyle.Join = LineJoin.Miter
            baseStyle.Opacity = 1.0F
            baseStyle.FillOpacity = 1.0F
            baseStyle.StrokeOpacity = 1.0F

            Using m As New Matrix(scale, 0, 0, scale, offX, offY)
                Dim rs As SvgStyle = Resolve(root, baseStyle)
                DrawChildren(g, root, rs, m)
            End Using
        End Using
        Return bmp
    End Function

    ' Icon din SVG. Handle-ul trebuie eliberat cu DestroyIcon la iesire.
    Public Shared Function ToIcon(svg As String, size As Integer) As Icon
        Using bmp As Bitmap = Render(svg, size)
            Return Icon.FromHandle(bmp.GetHicon())
        End Using
    End Function

    ' ------------------------------------------------------------ desenare ---
    Private Shared Sub DrawChildren(g As Graphics, parent As XmlElement, st As SvgStyle, ctm As Matrix)
        For Each node As XmlNode In parent.ChildNodes
            Dim el As XmlElement = TryCast(node, XmlElement)
            If el IsNot Nothing Then DrawElement(g, el, st, ctm)
        Next
    End Sub

    Private Shared Sub DrawElement(g As Graphics, el As XmlElement, parentStyle As SvgStyle, parentCtm As Matrix)
        Dim st As SvgStyle = Resolve(el, parentStyle)
        Using ctm As Matrix = parentCtm.Clone()
            ApplyTransform(Prop(el, "transform"), ctm)
            Select Case el.LocalName
                Case "g"
                    DrawChildren(g, el, st, ctm)
                Case "rect", "circle", "ellipse", "line", "polyline", "polygon", "path"
                    Using gp As GraphicsPath = BuildPath(el)
                        If gp IsNot Nothing Then Paint(g, gp, st, ctm)
                    End Using
            End Select
        End Using
    End Sub

    Private Shared Sub Paint(g As Graphics, gp As GraphicsPath, st As SvgStyle, ctm As Matrix)
        g.Transform = ctm
        gp.FillMode = If(st.EvenOdd, FillMode.Alternate, FillMode.Winding)
        If st.Fill.A > 0 Then
            Using b As New SolidBrush(WithOpacity(st.Fill, st.FillOpacity * st.Opacity))
                g.FillPath(b, gp)
            End Using
        End If
        If st.Stroke.A > 0 AndAlso st.StrokeWidth > 0 Then
            Using p As New Pen(WithOpacity(st.Stroke, st.StrokeOpacity * st.Opacity), st.StrokeWidth)
                p.StartCap = st.Cap
                p.EndCap = st.Cap
                p.LineJoin = st.Join
                p.MiterLimit = 4.0F
                g.DrawPath(p, gp)
            End Using
        End If
        g.ResetTransform()
    End Sub

    Private Shared Function WithOpacity(c As Color, op As Single) As Color
        Dim a As Integer = CInt(Math.Round(c.A * Math.Max(0.0F, Math.Min(1.0F, op))))
        Return Color.FromArgb(a, c.R, c.G, c.B)
    End Function

    ' ---------------------------------------------------------------- stil ---
    ' Valoare din style="..." (are prioritate) sau din atribut; Nothing daca lipseste.
    Private Shared Function Prop(el As XmlElement, name As String) As String
        If el.HasAttribute("style") Then
            For Each decl As String In el.GetAttribute("style").Split(";"c)
                Dim p As Integer = decl.IndexOf(":"c)
                If p > 0 AndAlso decl.Substring(0, p).Trim().ToLowerInvariant() = name Then
                    Return decl.Substring(p + 1).Trim()
                End If
            Next
        End If
        If el.HasAttribute(name) Then Return el.GetAttribute(name).Trim()
        Return Nothing
    End Function

    Private Shared Function Resolve(el As XmlElement, parent As SvgStyle) As SvgStyle
        Dim s As SvgStyle = parent
        Dim v As String

        v = Prop(el, "fill")
        If v IsNot Nothing Then s.Fill = ParseColor(v, s.Fill)
        v = Prop(el, "stroke")
        If v IsNot Nothing Then s.Stroke = ParseColor(v, s.Stroke)
        v = Prop(el, "stroke-width")
        If v IsNot Nothing Then s.StrokeWidth = Num(v)
        v = Prop(el, "stroke-linecap")
        If v IsNot Nothing Then
            Select Case v.ToLowerInvariant()
                Case "round" : s.Cap = LineCap.Round
                Case "square" : s.Cap = LineCap.Square
                Case Else : s.Cap = LineCap.Flat
            End Select
        End If
        v = Prop(el, "stroke-linejoin")
        If v IsNot Nothing Then
            Select Case v.ToLowerInvariant()
                Case "round" : s.Join = LineJoin.Round
                Case "bevel" : s.Join = LineJoin.Bevel
                Case Else : s.Join = LineJoin.Miter
            End Select
        End If
        v = Prop(el, "fill-rule")
        If v IsNot Nothing Then s.EvenOdd = (v.ToLowerInvariant() = "evenodd")
        v = Prop(el, "fill-opacity")
        If v IsNot Nothing Then s.FillOpacity = Num(v)
        v = Prop(el, "stroke-opacity")
        If v IsNot Nothing Then s.StrokeOpacity = Num(v)
        v = Prop(el, "opacity")
        If v IsNot Nothing Then s.Opacity = s.Opacity * Num(v)     ' aproximare: se inmulteste pe descendenti
        Return s
    End Function

    Private Shared Function ParseColor(v As String, current As Color) As Color
        v = v.Trim()
        Dim lower As String = v.ToLowerInvariant()
        If lower = "none" OrElse lower = "transparent" Then Return Color.Transparent
        If lower = "currentcolor" Then Return current
        If v.StartsWith("#") Then
            Dim hex As String = v.Substring(1)
            If hex.Length = 3 Then hex = hex.Substring(0, 1) & hex.Substring(0, 1) & hex.Substring(1, 1) & hex.Substring(1, 1) & hex.Substring(2, 1) & hex.Substring(2, 1)
            If hex.Length = 6 Then
                Dim rgb As Integer
                If Integer.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, rgb) Then
                    Return Color.FromArgb(255, (rgb >> 16) And &HFF, (rgb >> 8) And &HFF, rgb And &HFF)
                End If
            End If
            Return current
        End If
        Dim m As Match = RgbRx.Match(v)
        If m.Success Then
            Return Color.FromArgb(255, Math.Min(255, CInt(m.Groups(1).Value)), Math.Min(255, CInt(m.Groups(2).Value)), Math.Min(255, CInt(m.Groups(3).Value)))
        End If
        Dim named As Color = Color.FromName(v)
        If named.IsKnownColor Then Return Color.FromArgb(255, named.R, named.G, named.B)
        Return current
    End Function

    Private Shared Function Num(s As String) As Single
        Dim m As Match = NumRx.Match(s)
        If Not m.Success Then Return 0.0F
        Return CSng(Double.Parse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture))
    End Function

    ' ------------------------------------------------------------ transform ---
    Private Shared Sub ApplyTransform(t As String, ctm As Matrix)
        If t Is Nothing OrElse t.Length = 0 Then Return
        For Each m As Match In TransformRx.Matches(t)
            Dim a As New List(Of Single)()
            For Each n As Match In NumRx.Matches(m.Groups(2).Value)
                a.Add(Num(n.Value))
            Next
            Select Case m.Groups(1).Value
                Case "translate"
                    If a.Count >= 1 Then ctm.Translate(a(0), If(a.Count > 1, a(1), 0.0F), MatrixOrder.Prepend)
                Case "scale"
                    If a.Count >= 1 Then ctm.Scale(a(0), If(a.Count > 1, a(1), a(0)), MatrixOrder.Prepend)
                Case "rotate"
                    If a.Count >= 3 Then
                        ctm.Translate(a(1), a(2), MatrixOrder.Prepend)
                        ctm.Rotate(a(0), MatrixOrder.Prepend)
                        ctm.Translate(-a(1), -a(2), MatrixOrder.Prepend)
                    ElseIf a.Count >= 1 Then
                        ctm.Rotate(a(0), MatrixOrder.Prepend)
                    End If
                Case "skewX"
                    If a.Count >= 1 Then
                        Using sk As New Matrix(1, 0, CSng(Math.Tan(a(0) * Math.PI / 180.0)), 1, 0, 0)
                            ctm.Multiply(sk, MatrixOrder.Prepend)
                        End Using
                    End If
                Case "skewY"
                    If a.Count >= 1 Then
                        Using sk As New Matrix(1, CSng(Math.Tan(a(0) * Math.PI / 180.0)), 0, 1, 0, 0)
                            ctm.Multiply(sk, MatrixOrder.Prepend)
                        End Using
                    End If
                Case "matrix"
                    If a.Count >= 6 Then
                        Using mx As New Matrix(a(0), a(1), a(2), a(3), a(4), a(5))
                            ctm.Multiply(mx, MatrixOrder.Prepend)
                        End Using
                    End If
            End Select
        Next
    End Sub

    ' ----------------------------------------------------------- geometrie ---
    Private Shared Function Attr(el As XmlElement, name As String) As Single
        If el.HasAttribute(name) Then Return Num(el.GetAttribute(name))
        Return 0.0F
    End Function

    Private Shared Function BuildPath(el As XmlElement) As GraphicsPath
        Dim gp As New GraphicsPath()
        Select Case el.LocalName
            Case "rect"
                Dim x As Single = Attr(el, "x"), y As Single = Attr(el, "y")
                Dim w As Single = Attr(el, "width"), h As Single = Attr(el, "height")
                Dim rx As Single = Attr(el, "rx"), ry As Single = Attr(el, "ry")
                If rx > 0 AndAlso ry <= 0 AndAlso Not el.HasAttribute("ry") Then ry = rx
                If ry > 0 AndAlso rx <= 0 AndAlso Not el.HasAttribute("rx") Then rx = ry
                If w <= 0 OrElse h <= 0 Then Return gp
                If rx <= 0 OrElse ry <= 0 Then
                    gp.AddRectangle(New RectangleF(x, y, w, h))
                Else
                    rx = Math.Min(rx, w / 2.0F) : ry = Math.Min(ry, h / 2.0F)
                    Dim dx As Single = rx * 2.0F, dy As Single = ry * 2.0F
                    gp.StartFigure()
                    gp.AddArc(x, y, dx, dy, 180, 90)
                    gp.AddArc(x + w - dx, y, dx, dy, 270, 90)
                    gp.AddArc(x + w - dx, y + h - dy, dx, dy, 0, 90)
                    gp.AddArc(x, y + h - dy, dx, dy, 90, 90)
                    gp.CloseFigure()
                End If
            Case "circle"
                Dim r As Single = Attr(el, "r")
                If r > 0 Then gp.AddEllipse(Attr(el, "cx") - r, Attr(el, "cy") - r, r * 2.0F, r * 2.0F)
            Case "ellipse"
                Dim rx As Single = Attr(el, "rx"), ry As Single = Attr(el, "ry")
                If rx > 0 AndAlso ry > 0 Then gp.AddEllipse(Attr(el, "cx") - rx, Attr(el, "cy") - ry, rx * 2.0F, ry * 2.0F)
            Case "line"
                gp.AddLine(Attr(el, "x1"), Attr(el, "y1"), Attr(el, "x2"), Attr(el, "y2"))
            Case "polyline", "polygon"
                Dim pts As New List(Of PointF)()
                Dim nums As MatchCollection = NumRx.Matches(If(el.GetAttribute("points"), ""))
                For i As Integer = 0 To nums.Count - 2 Step 2
                    pts.Add(New PointF(Num(nums(i).Value), Num(nums(i + 1).Value)))
                Next
                If pts.Count >= 2 Then
                    gp.AddLines(pts.ToArray())
                    If el.LocalName = "polygon" Then gp.CloseFigure()
                End If
            Case "path"
                ParsePathData(gp, If(el.GetAttribute("d"), ""))
        End Select
        Return gp
    End Function

    Private Shared Function ArgCount(cmd As Char) As Integer
        Select Case Char.ToUpperInvariant(cmd)
            Case "M"c, "L"c, "T"c : Return 2
            Case "H"c, "V"c : Return 1
            Case "C"c : Return 6
            Case "S"c, "Q"c : Return 4
            Case "A"c : Return 7
            Case Else : Return 0
        End Select
    End Function

    Private Shared Sub ParsePathData(gp As GraphicsPath, d As String)
        Dim tk As MatchCollection = PathRx.Matches(d)
        Dim i As Integer = 0
        Dim cmd As Char = Char.MinValue
        Dim prev As Char = Char.MinValue
        Dim x As Single = 0, y As Single = 0          ' punctul curent
        Dim sx As Single = 0, sy As Single = 0        ' inceputul subpath-ului
        Dim lcx As Single = 0, lcy As Single = 0      ' ultimul punct de control (pentru S si T)
        Dim a(6) As Single

        While i < tk.Count
            Dim t As String = tk(i).Value
            If Char.IsLetter(t(0)) Then
                cmd = t(0)
                i += 1
                If cmd = "Z"c OrElse cmd = "z"c Then
                    gp.CloseFigure()
                    x = sx : y = sy
                    prev = "Z"c
                    Continue While
                End If
            ElseIf cmd = Char.MinValue OrElse cmd = "Z"c OrElse cmd = "z"c Then
                i += 1                               ' numar fara comanda: ignorat
                Continue While
            End If

            Dim n As Integer = ArgCount(cmd)
            If n = 0 OrElse i + n > tk.Count Then Exit While
            Dim bad As Boolean = False
            For k As Integer = 0 To n - 1
                Dim s As String = tk(i + k).Value
                If Char.IsLetter(s(0)) Then
                    bad = True
                Else
                    a(k) = Num(s)
                End If
            Next
            If bad Then
                i += 1
                Continue While
            End If
            i += n

            Dim rel As Boolean = Char.IsLower(cmd)
            Dim ox As Single = If(rel, x, 0.0F)
            Dim oy As Single = If(rel, y, 0.0F)
            Dim op As Char = Char.ToUpperInvariant(cmd)

            Select Case op
                Case "M"c
                    x = a(0) + ox : y = a(1) + oy
                    sx = x : sy = y
                    gp.StartFigure()
                    cmd = If(rel, "l"c, "L"c)          ' perechile urmatoare sunt linii
                Case "L"c
                    Dim nx As Single = a(0) + ox, ny As Single = a(1) + oy
                    gp.AddLine(x, y, nx, ny)
                    x = nx : y = ny
                Case "H"c
                    Dim nx As Single = a(0) + ox
                    gp.AddLine(x, y, nx, y)
                    x = nx
                Case "V"c
                    Dim ny As Single = a(0) + oy
                    gp.AddLine(x, y, x, ny)
                    y = ny
                Case "C"c
                    Dim x1 As Single = a(0) + ox, y1 As Single = a(1) + oy
                    Dim x2 As Single = a(2) + ox, y2 As Single = a(3) + oy
                    Dim nx As Single = a(4) + ox, ny As Single = a(5) + oy
                    gp.AddBezier(x, y, x1, y1, x2, y2, nx, ny)
                    lcx = x2 : lcy = y2
                    x = nx : y = ny
                Case "S"c
                    Dim x1 As Single = x, y1 As Single = y
                    If prev = "C"c OrElse prev = "S"c Then
                        x1 = 2.0F * x - lcx : y1 = 2.0F * y - lcy
                    End If
                    Dim x2 As Single = a(0) + ox, y2 As Single = a(1) + oy
                    Dim nx As Single = a(2) + ox, ny As Single = a(3) + oy
                    gp.AddBezier(x, y, x1, y1, x2, y2, nx, ny)
                    lcx = x2 : lcy = y2
                    x = nx : y = ny
                Case "Q"c
                    Dim qx As Single = a(0) + ox, qy As Single = a(1) + oy
                    Dim nx As Single = a(2) + ox, ny As Single = a(3) + oy
                    AddQuad(gp, x, y, qx, qy, nx, ny)
                    lcx = qx : lcy = qy
                    x = nx : y = ny
                Case "T"c
                    Dim qx As Single = x, qy As Single = y
                    If prev = "Q"c OrElse prev = "T"c Then
                        qx = 2.0F * x - lcx : qy = 2.0F * y - lcy
                    End If
                    Dim nx As Single = a(0) + ox, ny As Single = a(1) + oy
                    AddQuad(gp, x, y, qx, qy, nx, ny)
                    lcx = qx : lcy = qy
                    x = nx : y = ny
                Case "A"c
                    Dim nx As Single = a(5) + ox, ny As Single = a(6) + oy
                    AddSvgArc(gp, x, y, a(0), a(1), a(2), a(3) <> 0, a(4) <> 0, nx, ny)
                    x = nx : y = ny
            End Select
            prev = op
        End While
    End Sub

    Private Shared Sub AddQuad(gp As GraphicsPath, x0 As Single, y0 As Single, qx As Single, qy As Single, x1 As Single, y1 As Single)
        Dim c1x As Single = x0 + 2.0F / 3.0F * (qx - x0), c1y As Single = y0 + 2.0F / 3.0F * (qy - y0)
        Dim c2x As Single = x1 + 2.0F / 3.0F * (qx - x1), c2y As Single = y1 + 2.0F / 3.0F * (qy - y1)
        gp.AddBezier(x0, y0, c1x, c1y, c2x, c2y, x1, y1)
    End Sub

    ' Arc SVG (parametrizare endpoint) -> curbe Bezier cubice, cel mult 90 grade fiecare
    Private Shared Sub AddSvgArc(gp As GraphicsPath, x0 As Double, y0 As Double, rx As Double, ry As Double, rotDeg As Double, large As Boolean, sweep As Boolean, x1 As Double, y1 As Double)
        If x0 = x1 AndAlso y0 = y1 Then Return
        rx = Math.Abs(rx) : ry = Math.Abs(ry)
        If rx = 0 OrElse ry = 0 Then
            gp.AddLine(CSng(x0), CSng(y0), CSng(x1), CSng(y1))
            Return
        End If
        Dim phi As Double = rotDeg * Math.PI / 180.0
        Dim cosP As Double = Math.Cos(phi), sinP As Double = Math.Sin(phi)
        Dim dx2 As Double = (x0 - x1) / 2.0, dy2 As Double = (y0 - y1) / 2.0
        Dim xp As Double = cosP * dx2 + sinP * dy2
        Dim yp As Double = -sinP * dx2 + cosP * dy2
        Dim lam As Double = (xp * xp) / (rx * rx) + (yp * yp) / (ry * ry)
        If lam > 1.0 Then
            Dim sc As Double = Math.Sqrt(lam)
            rx *= sc : ry *= sc
        End If
        Dim num As Double = rx * rx * ry * ry - rx * rx * yp * yp - ry * ry * xp * xp
        Dim den As Double = rx * rx * yp * yp + ry * ry * xp * xp
        Dim coef As Double = 0.0
        If den <> 0 Then coef = Math.Sqrt(Math.Max(0.0, num / den))
        If large = sweep Then coef = -coef
        Dim cxp As Double = coef * rx * yp / ry
        Dim cyp As Double = -coef * ry * xp / rx
        Dim cx As Double = cosP * cxp - sinP * cyp + (x0 + x1) / 2.0
        Dim cy As Double = sinP * cxp + cosP * cyp + (y0 + y1) / 2.0
        Dim th1 As Double = Math.Atan2((yp - cyp) / ry, (xp - cxp) / rx)
        Dim th2 As Double = Math.Atan2((-yp - cyp) / ry, (-xp - cxp) / rx)
        Dim dth As Double = th2 - th1
        If sweep AndAlso dth < 0 Then dth += 2.0 * Math.PI
        If (Not sweep) AndAlso dth > 0 Then dth -= 2.0 * Math.PI

        Dim n As Integer = CInt(Math.Ceiling(Math.Abs(dth) / (Math.PI / 2.0) - 0.000001))
        If n < 1 Then n = 1
        Dim delta As Double = dth / n
        Dim t As Double = 4.0 / 3.0 * Math.Tan(delta / 4.0)
        Dim px As Double = x0, py As Double = y0

        For k As Integer = 0 To n - 1
            Dim a As Double = th1 + k * delta
            Dim b As Double = a + delta
            Dim cosA As Double = Math.Cos(a), sinA As Double = Math.Sin(a)
            Dim cosB As Double = Math.Cos(b), sinB As Double = Math.Sin(b)
            Dim u1 As Double = cosA - t * sinA, v1 As Double = sinA + t * cosA
            Dim u2 As Double = cosB + t * sinB, v2 As Double = sinB - t * cosB
            Dim c1x As Double = cx + rx * cosP * u1 - ry * sinP * v1
            Dim c1y As Double = cy + rx * sinP * u1 + ry * cosP * v1
            Dim c2x As Double = cx + rx * cosP * u2 - ry * sinP * v2
            Dim c2y As Double = cy + rx * sinP * u2 + ry * cosP * v2
            Dim ex As Double = cx + rx * cosP * cosB - ry * sinP * sinB
            Dim ey As Double = cy + rx * sinP * cosB + ry * cosP * sinB
            If k = n - 1 Then
                ex = x1 : ey = y1
            End If
            gp.AddBezier(CSng(px), CSng(py), CSng(c1x), CSng(c1y), CSng(c2x), CSng(c2y), CSng(ex), CSng(ey))
            px = ex : py = ey
        Next
    End Sub

End Class

' ============================================================================
'  SETARI (fisier .ini in %APPDATA%)
' ============================================================================
Friend NotInheritable Class AppSettings

    Public Property Limba As String = "ro-RO"
    Public Property Notificari As Boolean = True
    Public Property Auto As Boolean = True          ' monitorizarea porneste activa
    Public Property Startup As Boolean = True       ' porneste cu Windows
    Public Property Timp As Boolean = False         ' insereaza data/ora in .txt

    Private Shared ReadOnly Property FilePath As String
        Get
            Return IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Program.AppName, Program.AppName & ".ini")
        End Get
    End Property

    Public Shared Function Load() As AppSettings
        Dim s As New AppSettings()
        Try
            If IO.File.Exists(FilePath) Then
                For Each line As String In IO.File.ReadAllLines(FilePath, Encoding.UTF8)
                    Dim p As Integer = line.IndexOf("="c)
                    If p <= 0 Then Continue For
                    Dim k As String = line.Substring(0, p).Trim().ToLowerInvariant()
                    Dim v As String = line.Substring(p + 1).Trim()
                    Dim b As Boolean
                    Select Case k
                        Case "limba" : s.Limba = If(v = "en-US", "en-US", "ro-RO")
                        Case "notificari" : If Boolean.TryParse(v, b) Then s.Notificari = b
                        Case "auto" : If Boolean.TryParse(v, b) Then s.Auto = b
                        Case "startup" : If Boolean.TryParse(v, b) Then s.Startup = b
                        Case "timp" : If Boolean.TryParse(v, b) Then s.Timp = b
                    End Select
                Next
            End If
        Catch
            ' fisier lipsa/corupt: ramanem pe valorile implicite
        End Try
        Return s
    End Function

    Public Sub Save()
        IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(FilePath))
        IO.File.WriteAllLines(FilePath, New String() {
            "limba=" & Limba,
            "notificari=" & Notificari.ToString(),
            "auto=" & Auto.ToString(),
            "startup=" & Startup.ToString(),
            "timp=" & Timp.ToString()}, Encoding.UTF8)
    End Sub

End Class

' ============================================================================
'  FORMULARUL (fereastra de setari + receptorul de Ctrl+CapsLock + tray)
' ============================================================================
Public Class MyCH
    Inherits Form

#Region "Campuri"
    Private Const WM_HOTKEY As Integer = &H312
    Private Const HOTKEY_ID As Integer = 200
    Private Const MOD_CONTROL As UInteger = &H2UI
    Private Const MOD_NOREPEAT As UInteger = &H4000UI
    Private Const VK_CAPITAL As UInteger = &H14UI

    Private ReadOnly docsDir As String = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
    Private ReadOnly saveDir As String = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Program.AppName)
    ' UTF-8 cu BOM: diacriticele (a, s, t) se vad corect in Notepad si in browser
    Private ReadOnly utf8Bom As New UTF8Encoding(True)

    Private settings As AppSettings
    Private tJurnal As String = "Jurnal"
    Private tSursa As String = "Sursa"
    Private timeFmt As String = "dd MMMM yyyy, HH:mm:ss"
    Private msgNimic As String = "Nimic selectat"

    Private Activ1 As Boolean       ' monitorizare activa / in pauza
    Private busy As Boolean         ' o captura este in curs
    Private hotkeyOn As Boolean     ' Ctrl+CapsLock inregistrat
    Private cleanedUp As Boolean

    ' resurse desenate din SVG
    Private icoActive As Icon, icoPaused As Icon, icoForm As Icon
    Private bmpActive As Bitmap, bmpPaused As Bitmap, bmpPencil As Bitmap, bmpScript As Bitmap, bmpCancel As Bitmap

    ' controale
    Private WithEvents NotifyIcon1 As NotifyIcon
    Private WithEvents ContextMenuStrip1 As ContextMenuStrip
    Private WithEvents mnupauza As ToolStripMenuItem
    Private WithEvents mnuSettings As ToolStripMenuItem
    Private WithEvents mnudeschid As ToolStripMenuItem
    Private WithEvents mnustop As ToolStripMenuItem
    Private WithEvents Button1 As Button
    Private WithEvents ComboBox1 As ComboBox
    Private WithEvents Label1 As Label
    Private WithEvents CheckBox1 As CheckBox
    Private WithEvents CheckBox2 As CheckBox
    Private WithEvents CheckBox3 As CheckBox
    Private WithEvents Label2 As Label

    Private ReadOnly Property LogPath As String
        Get
            Return IO.Path.Combine(docsDir, Program.AppName & " " & tJurnal & ".htm")
        End Get
    End Property
#End Region

#Region "Constructie interfata"
    Public Sub New()
        MyBase.New()
        settings = AppSettings.Load()

        ' iconite si imagini la dimensiunea sistemului (DPI)
        Dim sm As Integer = SystemInformation.SmallIconSize.Width
        icoActive = SvgRenderer.ToIcon(Res.IconPlay, sm)
        icoPaused = SvgRenderer.ToIcon(Res.IconStop, sm)
        icoForm = SvgRenderer.ToIcon(Res.IconPlay, SystemInformation.IconSize.Width)
        bmpActive = SvgRenderer.Render(Res.IconPlay, sm)
        bmpPaused = SvgRenderer.Render(Res.IconStop, sm)
        bmpPencil = SvgRenderer.Render(Res.IconPencil, sm)
        bmpScript = SvgRenderer.Render(Res.IconScript, sm)
        bmpCancel = SvgRenderer.Render(Res.IconCancel, sm)

        BuildUi(sm)
        Activ1 = settings.Auto
        CreateHandle()                  ' fereastra exista (primeste WM_HOTKEY) chiar daca nu e afisata
        ApplyLanguage()                 ' texte + iconita + hotkey

        If settings.Startup Then ApplyStartup(True)     ' reimprospateaza calea la fiecare pornire
        Try
            RotateLogIfNeeded()
            EnsureLogExists()
        Catch ex As Exception
            Notify(ex.Message, ToolTipIcon.Error, True)
        End Try

        mnudeschid.Enabled = True
        NotifyIcon1.Visible = True
        Notify("Control CapsLock => .txt", ToolTipIcon.Info, True)
    End Sub

    Private Sub BuildUi(sm As Integer)
        SuspendLayout()

        ' ---- meniu tray ----
        mnupauza = New ToolStripMenuItem()
        mnuSettings = New ToolStripMenuItem()
        mnudeschid = New ToolStripMenuItem()
        mnustop = New ToolStripMenuItem()
        mnupauza.Name = "mnupauza"
        mnuSettings.Name = "mnuSettings"
        mnudeschid.Name = "mnudeschid"
        mnustop.Name = "mnustop"
        mnuSettings.Image = bmpPencil
        mnudeschid.Image = bmpScript
        mnustop.Image = bmpCancel
        mnudeschid.Enabled = False

        ContextMenuStrip1 = New ContextMenuStrip()
        ContextMenuStrip1.ImageScalingSize = New Size(sm, sm)
        ContextMenuStrip1.Items.AddRange(New ToolStripItem() {mnupauza, mnuSettings, mnudeschid, mnustop})
        ContextMenuStrip1.Name = "ContextMenuStrip1"
        ContextMenuStrip1.Text = "my Clipboard History"

        NotifyIcon1 = New NotifyIcon()
        NotifyIcon1.BalloonTipIcon = ToolTipIcon.Info
        NotifyIcon1.ContextMenuStrip = ContextMenuStrip1
        NotifyIcon1.Icon = icoActive
        NotifyIcon1.Text = "Control CapsLock=> .txt"

        ' ---- controale fereastra setari ----
        Label1 = New Label()
        Label1.AutoSize = True
        Label1.Margin = New Padding(0, 0, 0, 4)

        ComboBox1 = New ComboBox()
        ComboBox1.DropDownStyle = ComboBoxStyle.DropDownList
        ComboBox1.Font = New Font("Segoe UI", 11.0F, FontStyle.Bold)
        ComboBox1.Items.AddRange(New Object() {"ro-RO", "en-US"})
        ComboBox1.Width = 190
        ComboBox1.Margin = New Padding(0, 0, 0, 14)

        CheckBox1 = New CheckBox()
        CheckBox1.AutoSize = True
        CheckBox1.Margin = New Padding(0, 0, 0, 10)

        CheckBox3 = New CheckBox()
        CheckBox3.AutoSize = True
        CheckBox3.Margin = New Padding(0, 0, 0, 10)

        CheckBox2 = New CheckBox()
        CheckBox2.AutoSize = True
        CheckBox2.Margin = New Padding(0, 0, 0, 14)

        Button1 = New Button()
        Button1.Width = 190
        Button1.Height = 28
        Button1.Margin = New Padding(0, 0, 0, 8)

        Label2 = New Label()
        Label2.AutoSize = True
        Label2.Font = New Font("Monotype Corsiva", 12.0F, FontStyle.Bold Or FontStyle.Italic)
        Label2.ForeColor = Color.OrangeRed
        Label2.Cursor = Cursors.Hand
        Label2.Text = "@ atiSoro"
        Label2.Margin = New Padding(0)

        Dim tl As New TableLayoutPanel()
        tl.AutoSize = True
        tl.AutoSizeMode = AutoSizeMode.GrowAndShrink
        tl.ColumnCount = 1
        tl.Dock = DockStyle.Fill
        tl.Padding = New Padding(14)
        tl.Controls.Add(Label1)
        tl.Controls.Add(ComboBox1)
        tl.Controls.Add(CheckBox1)
        tl.Controls.Add(CheckBox3)
        tl.Controls.Add(CheckBox2)
        tl.Controls.Add(Button1)
        tl.Controls.Add(Label2)
        Label2.Anchor = AnchorStyles.Right

        ' ---- formular ----
        AutoScaleDimensions = New SizeF(96.0F, 96.0F)
        AutoScaleMode = AutoScaleMode.Dpi
        AutoSize = True
        AutoSizeMode = AutoSizeMode.GrowAndShrink
        BackColor = SystemColors.Info
        Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        FormBorderStyle = FormBorderStyle.FixedToolWindow
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterScreen
        Text = "My Clipboard History"
        Icon = icoForm
        AcceptButton = Button1
        ContextMenuStrip = ContextMenuStrip1
        Controls.Add(tl)

        ResumeLayout(False)
        PerformLayout()
    End Sub

    ' Texte in limba aleasa (se aplica imediat, fara restart)
    Private Sub ApplyLanguage()
        If settings.Limba = "en-US" Then
            mnuSettings.Text = "&Settings"
            mnudeschid.Text = "&Open log"
            mnudeschid.ToolTipText = "Open the log file"
            mnustop.Text = "E&xit"
            Label1.Text = "Change language:"
            CheckBox1.Text = "Show notification?"
            CheckBox3.Text = "Insert time in text?"
            CheckBox2.Text = "Start with Windows?"
            Button1.Text = "Save"
            tJurnal = "Log" : tSursa = "Source" : msgNimic = "Nothing selected"
            timeFmt = "MMM d yyyy H:mm:ss"
        Else
            mnuSettings.Text = "&Setări"
            mnudeschid.Text = "&Deschide jurnal"
            mnudeschid.ToolTipText = "Deschide fișierul cu înregistrările (jurnalul)"
            mnustop.Text = "I&eșire"
            Label1.Text = "Selectare regională:"
            CheckBox1.Text = "Afișează notificări?"
            CheckBox3.Text = "Inserează ora în text?"
            CheckBox2.Text = "Pornește cu Windows?"
            Button1.Text = "Salvare"
            tJurnal = "Jurnal" : tSursa = "Sursa" : msgNimic = "Nimic selectat"
            timeFmt = "dd MMMM yyyy, HH:mm:ss"
        End If
        ApplyMonitorState()
    End Sub

    ' Iconita / textul meniului / hotkey-ul in functie de Activ1 (la start si la pauza)
    Private Sub ApplyMonitorState()
        Dim en As Boolean = (settings.Limba = "en-US")
        If Activ1 Then
            SetHotkey(True)
            NotifyIcon1.Icon = icoActive
            NotifyIcon1.Text = "Control CapsLock=> .txt"
            mnupauza.Image = bmpActive
            mnupauza.Text = If(en, "&Monitor On", "&Monitor Activ")
        Else
            SetHotkey(False)
            NotifyIcon1.Icon = icoPaused
            NotifyIcon1.Text = "Control CapsLock=> Ø"
            mnupauza.Image = bmpPaused
            mnupauza.Text = If(en, "&Monitor Off", "&Monitor Inactiv")
        End If
    End Sub
#End Region

#Region "Meniu / interfata"
    Private Sub mnustop_Click(sender As Object, e As EventArgs) Handles mnustop.Click
        Application.Exit()
    End Sub

    Private Sub mnupauza_Click(sender As Object, e As EventArgs) Handles mnupauza.Click
        Activ1 = Not Activ1
        ApplyMonitorState()
    End Sub

    Private Sub mnudeschid_Click(sender As Object, e As EventArgs) Handles mnudeschid.Click
        If IO.File.Exists(LogPath) Then OpenShell(LogPath)
    End Sub

    Private Sub NotifyIcon1_MouseDown(sender As Object, e As MouseEventArgs) Handles NotifyIcon1.MouseDown
        If e.Button = MouseButtons.Left Then ShowSettings()
    End Sub

    Private Sub mnuSettings_Click(sender As Object, e As EventArgs) Handles mnuSettings.Click
        ShowSettings()
    End Sub

    Private Sub ShowSettings()
        ComboBox1.Text = settings.Limba
        CheckBox1.Checked = settings.Notificari
        CheckBox2.Checked = settings.Startup
        CheckBox3.Checked = settings.Timp
        ShowInTaskbar = True
        If Not Visible Then Show()
        WindowState = FormWindowState.Normal
        Activate()
    End Sub

    Private Sub HideSettings()
        Hide()
        ShowInTaskbar = False
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        settings.Limba = If(ComboBox1.Text = "en-US", "en-US", "ro-RO")
        settings.Notificari = CheckBox1.Checked
        settings.Startup = CheckBox2.Checked
        settings.Timp = CheckBox3.Checked
        Try
            settings.Save()
        Catch ex As Exception
            Notify(ex.Message, ToolTipIcon.Error, True)
        End Try
        ApplyStartup(settings.Startup)
        ApplyLanguage()
        Try
            RotateLogIfNeeded()
            EnsureLogExists()
        Catch ex As Exception
            Notify(ex.Message, ToolTipIcon.Error, True)
        End Try
        HideSettings()
    End Sub

    Private Sub Label2_Click(sender As Object, e As EventArgs) Handles Label2.Click
        OpenShell("http://atis.us.to")
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.Escape AndAlso Visible Then
            HideSettings()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    ' X-ul / Alt+F4 pe fereastra de setari doar o ascunde; iesirea se face din meniu (Exit)
    Private Sub MyCH_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        If e.CloseReason = CloseReason.UserClosing Then
            e.Cancel = True
            HideSettings()
        End If
    End Sub

    Private Shared Sub OpenShell(target As String)
        Try
            Process.Start(New ProcessStartInfo(target) With {.UseShellExecute = True})
        Catch ex As Exception
            MessageBox.Show(ex.Message, Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
        End Try
    End Sub

    ' Pornire cu Windows: cheia Run din registrul utilizatorului (nu mai e nevoie de COM)
     Private Sub ApplyStartup(enable As Boolean)
        Try
            Using key As RegistryKey = Registry.CurrentUser.OpenSubKey("Software\Microsoft\Windows\CurrentVersion\Run", True)
                If key IsNot Nothing Then
                    If enable Then
                        key.SetValue(Program.AppName, """" & Application.ExecutablePath & """")
                    Else
                        key.DeleteValue(Program.AppName, False)
                    End If
                End If
            End Using
        Catch ex As Exception
            Notify(ex.Message, ToolTipIcon.Error, True)
        End Try
    End Sub
    
       ' Balon in tray. Erorile (always:=True) apar indiferent de setarea "Notificari".
    Private Sub Notify(text As String, icon As ToolTipIcon, Optional always As Boolean = False)
        If Not always AndAlso Not settings.Notificari Then Return
        NotifyIcon1.BalloonTipTitle = Program.AppName
        NotifyIcon1.BalloonTipText = text
        NotifyIcon1.BalloonTipIcon = icon
        NotifyIcon1.ShowBalloonTip(1000)
    End Sub
#End Region

#Region "Hotkey"
    Private Sub SetHotkey(enable As Boolean)
        If enable = hotkeyOn Then Return
        If enable Then
            hotkeyOn = RegisterHotKey(Handle, HOTKEY_ID, MOD_CONTROL Or MOD_NOREPEAT, VK_CAPITAL)
            If Not hotkeyOn Then
                Notify(If(settings.Limba = "en-US", "Ctrl+CapsLock is used by another program.", "Ctrl+CapsLock este folosit de alt program."), ToolTipIcon.Warning, True)
            End If
        Else
            UnregisterHotKey(Handle, HOTKEY_ID)
            hotkeyOn = False
        End If
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        If m.Msg = WM_HOTKEY AndAlso m.WParam.ToInt32() = HOTKEY_ID AndAlso Activ1 Then
            CaptureClipboardAsync()
        End If
        MyBase.WndProc(m)
    End Sub
#End Region

#Region "Captura"
    Private Async Sub CaptureClipboardAsync()
        If busy Then Return
        busy = True
        Try
            Dim hWnd As IntPtr = GetForegroundWindow()
            If hWnd = IntPtr.Zero OrElse hWnd = Handle Then Return

            ' numele ferestrei (sau al procesului, daca fereastra nu are titlu)
            Dim title As String = GetWindowTitle(hWnd)
            If title.Length = 0 Then title = GetProcessName(hWnd)
            Dim fileName As String = SafeFileName(title)

            ' copiem selectia; Ctrl+CapsLock a schimbat starea CapsLock, o readucem
            Dim seqBefore As UInteger = GetClipboardSequenceNumber()
            SendKeys.SendWait("^c")
            SendKeys.Send("{CAPSLOCK}")

            ' asteptam (max ~0,6 s) sa se schimbe clipboardul, fara sa blocam interfata
            Dim waited As Integer = 0
            Do While GetClipboardSequenceNumber() = seqBefore AndAlso waited < 600
                Await Task.Delay(25)
                waited += 25
            Loop

            Dim text As String = String.Empty
            If GetClipboardSequenceNumber() <> seqBefore Then
                Await Task.Delay(30)            ' lasam aplicatia sursa sa termine scrierea
                text = Await ReadClipboardTextAsync()
            End If

            If text.Length = 0 Then
                Notify(msgNimic & Environment.NewLine & ":-(", ToolTipIcon.Error)
                Return
            End If

            If Not IO.Directory.Exists(saveDir) Then IO.Directory.CreateDirectory(saveDir)
            Dim filePath As String = IO.Path.Combine(saveDir, fileName & ".txt")
            Dim header As String = String.Empty
            If settings.Timp Then header = "--------------" & DateTime.Now.ToString(timeFmt) & "--------------" & Environment.NewLine
            IO.File.AppendAllText(filePath, header & text & Environment.NewLine, utf8Bom)

            WriteLog(fileName, text, filePath)
            Notify("+ in " & tJurnal & " = " & text.Length & Environment.NewLine & ":-)", ToolTipIcon.Info)
        Catch ex As Exception
            Notify(ex.Message, ToolTipIcon.Error, True)
        Finally
            busy = False
        End Try
    End Sub

    ' Citeste textul din clipboard; reincearca daca e blocat de alt proces
    Private Async Function ReadClipboardTextAsync() As Task(Of String)
        For i As Integer = 1 To 8
            Try
                If Clipboard.ContainsText() Then Return Clipboard.GetText()
                Return String.Empty
            Catch ex As ExternalException
                ' clipboard ocupat; mai incercam
            End Try
            Await Task.Delay(40)
        Next
        Return String.Empty
    End Function

    Private Shared Function SafeFileName(name As String) As String
        Dim invalid As Char() = IO.Path.GetInvalidFileNameChars()
        Dim chars As Char() = name.ToCharArray()
        For i As Integer = 0 To chars.Length - 1
            If chars(i) = "#"c OrElse Array.IndexOf(invalid, chars(i)) >= 0 Then chars(i) = " "c
        Next
        Dim s As String = New String(chars).Trim().TrimEnd("."c).Trim()
        If s.Length > 100 Then s = s.Substring(0, 100).TrimEnd()      ' evita caile > 260 caractere
        If s.Length = 0 Then s = "Clipboard"
        Return s
    End Function
#End Region

#Region "Jurnal HTML"
    Private Sub EnsureLogExists()
        If IO.File.Exists(LogPath) Then Return
        IO.File.WriteAllText(LogPath, "<!DOCTYPE html><html><head><meta charset=""utf-8""><title>" & Program.AppName & " " & tJurnal & "</title></head><body style='margin:8px'>Start (#" & Program.AppName & "#)", utf8Bom)
    End Sub

    ' Jurnalul mai vechi de 30 de zile se muta intr-un fisier Backup
    Private Sub RotateLogIfNeeded()
        If Not IO.File.Exists(LogPath) Then Return
        Dim created As Date = IO.File.GetCreationTime(LogPath)
        If (DateTime.Now - created).TotalDays <= 30 Then Return

        Dim baseName As String = IO.Path.Combine(docsDir, "Backup " & Program.AppName & " " & tJurnal & " " & created.ToString("yyyy-MM-dd") & "_" & DateTime.Today.ToString("yyyy-MM-dd"))
        Dim backup As String = baseName & ".htm"
        If IO.File.Exists(backup) Then backup = baseName & "_" & DateTime.Now.ToString("HHmmss") & ".htm"
        IO.File.Move(LogPath, backup)
    End Sub

    Private Sub WriteLog(source As String, copiedText As String, filePath As String)
        RotateLogIfNeeded()
        EnsureLogExists()

        Const cell As String = "border:1px solid #ccc"
        Const head As String = "background-color:#B8DBFD;border:1px solid #ccc"
        Dim html As New StringBuilder()
        html.Append("<table cellpadding='5' cellspacing='0' style='border:1px solid #ccc;word-break:break-all;font-size:9pt;font-family:arial;table-layout:fixed;width:100%'><tr>")
        html.Append("<td style='width:12%;").Append(cell).Append("'>").Append(DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss")).Append("</td>")
        html.Append("<th style='width:6%;").Append(head).Append("'>").Append(tSursa).Append("</th>")
        html.Append("<td style='width:18%;").Append(cell).Append("'><a href='").Append(New Uri(filePath).AbsoluteUri).Append("'>")
        html.Append(System.Net.WebUtility.HtmlEncode(source)).Append("</a></td>")
        html.Append("<th style='width:6%;").Append(head).Append("'>").Append(tJurnal).Append("</th>")
        html.Append("<td style='width:58%;white-space:pre-wrap;").Append(cell).Append("'>")
        html.Append(System.Net.WebUtility.HtmlEncode(copiedText)).Append("</td></tr></table>")

        IO.File.AppendAllText(LogPath, html.ToString(), utf8Bom)
    End Sub
#End Region

#Region "API Windows"
    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function RegisterHotKey(hWnd As IntPtr, id As Integer, fsModifiers As UInteger, vk As UInteger) As Boolean
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function UnregisterHotKey(hWnd As IntPtr, id As Integer) As Boolean
    End Function

    <DllImport("user32.dll")>
    Private Shared Function GetForegroundWindow() As IntPtr
    End Function

    <DllImport("user32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Shared Function GetWindowTextLength(hWnd As IntPtr) As Integer
    End Function

    <DllImport("user32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Shared Function GetWindowText(hWnd As IntPtr, lpString As StringBuilder, nMaxCount As Integer) As Integer
    End Function

    <DllImport("user32.dll")>
    Private Shared Function GetWindowThreadProcessId(hWnd As IntPtr, ByRef processId As UInteger) As UInteger
    End Function

    ' Creste de fiecare data cand se schimba clipboardul (chiar daca textul e identic)
    <DllImport("user32.dll")>
    Private Shared Function GetClipboardSequenceNumber() As UInteger
    End Function

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function DestroyIcon(hIcon As IntPtr) As Boolean
    End Function

    Private Shared Function GetWindowTitle(hWnd As IntPtr) As String
        Dim n As Integer = GetWindowTextLength(hWnd)
        If n <= 0 Then Return String.Empty
        Dim sb As New StringBuilder(n + 1)
        GetWindowText(hWnd, sb, sb.Capacity)
        Return sb.ToString()
    End Function

    Private Shared Function GetProcessName(hWnd As IntPtr) As String
        Try
            Dim pid As UInteger = 0UI
            GetWindowThreadProcessId(hWnd, pid)
            Using p As Process = Process.GetProcessById(CInt(pid))
                Return p.ProcessName
            End Using
        Catch
            Return String.Empty
        End Try
    End Function
#End Region

#Region "Curatare"
    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing AndAlso Not cleanedUp Then
            cleanedUp = True
            Try
                SetHotkey(False)
                NotifyIcon1.Visible = False
                NotifyIcon1.Dispose()
                ContextMenuStrip1.Dispose()
            Catch
            End Try
            For Each ico As Icon In New Icon() {icoActive, icoPaused, icoForm}
                If ico IsNot Nothing Then DestroyIcon(ico.Handle)
            Next
            For Each bmp As Bitmap In New Bitmap() {bmpActive, bmpPaused, bmpPencil, bmpScript, bmpCancel}
                If bmp IsNot Nothing Then bmp.Dispose()
            Next
        End If
        MyBase.Dispose(disposing)
    End Sub
#End Region

End Class
