class_name TouchButton
extends Control
## Çoklu dokunmayı destekleyen yuvarlak dokunmatik düğme.
## mode: "tap" (bir kez), "hold" (basılı tutma), "toggle" (aç/kapa)

signal pressed_down
signal released
signal tapped
signal toggled_state(on: bool)

var label := ""
var sublabel := ""
var mode := "tap"
var color := Color(0.15, 0.17, 0.22, 0.72)
var accent := Color(1.0, 0.78, 0.2)
var is_down := false
var toggled := false
var enabled := true
var touch_index := -1
var radius := 52.0
var _pulse := 0.0
var highlight := false
## Simge (metin yerine): turn_l, turn_r, tilt_f, tilt_b, roll_l, roll_r, gizmo
var icon := ""
## gizmo simgesi: elde tutulan eşyanın duruşu (oyuncuya göre) ve yarı boyutları
var gizmo_basis := Basis()
var gizmo_half := Vector3(0.3, 0.2, 0.2)


func _init(p_label: String = "", p_mode: String = "tap", p_radius: float = 52.0) -> void:
	label = p_label
	mode = p_mode
	radius = p_radius
	custom_minimum_size = Vector2(radius * 2.0, radius * 2.0)
	size = custom_minimum_size
	mouse_filter = Control.MOUSE_FILTER_IGNORE


func _process(delta: float) -> void:
	if highlight:
		_pulse += delta
		queue_redraw()


func contains(global_point: Vector2) -> bool:
	if not is_visible_in_tree():
		return false
	var c := get_global_rect().get_center()
	return global_point.distance_to(c) <= radius * 1.12 * get_global_transform().get_scale().x


func touch_down(index: int) -> void:
	if not enabled:
		return
	touch_index = index
	is_down = true
	match mode:
		"toggle":
			toggled = not toggled
			toggled_state.emit(toggled)
		"tap":
			tapped.emit()
	pressed_down.emit()
	Haptics.vibrate(12, 30)
	queue_redraw()


func touch_up() -> void:
	touch_index = -1
	if is_down:
		is_down = false
		released.emit()
	queue_redraw()


func set_label(text: String) -> void:
	if text != label:
		label = text
		queue_redraw()


func set_enabled(v: bool) -> void:
	if v != enabled:
		enabled = v
		if not v:
			touch_up()
		queue_redraw()


func _draw() -> void:
	var c := size * 0.5
	var bg := color
	if not enabled:
		bg = Color(bg, bg.a * 0.45)
	elif is_down or (mode == "toggle" and toggled):
		bg = accent.darkened(0.15)
	draw_circle(c, radius, bg)
	var ring := accent if enabled else Color(0.6, 0.6, 0.6, 0.5)
	if highlight and enabled:
		var a := 0.5 + 0.5 * sin(_pulse * 6.0)
		draw_arc(c, radius + 5.0, 0, TAU, 48, Color(accent, a), 4.0, true)
	draw_arc(c, radius - 1.5, 0, TAU, 48, Color(ring, 0.9), 3.0, true)
	if icon != "":
		_draw_icon(c, Color(0.1, 0.1, 0.1) if is_down and enabled else Color(1, 1, 1, 1.0 if enabled else 0.45))
		return
	var font := ThemeDB.fallback_font
	var fs := int(clampf(radius * 0.42, 14, 30))
	if label.length() > 6:
		fs = int(fs * 0.78)
	var txt_col := Color(0.1, 0.1, 0.1) if (is_down or (mode == "toggle" and toggled)) and enabled else Color(1, 1, 1, 1.0 if enabled else 0.5)
	var tw := font.get_string_size(label, HORIZONTAL_ALIGNMENT_CENTER, -1, fs).x
	var y := c.y + fs * 0.35
	if sublabel != "":
		y -= fs * 0.35
	draw_string(font, Vector2(c.x - tw * 0.5, y), label, HORIZONTAL_ALIGNMENT_LEFT, -1, fs, txt_col)
	if sublabel != "":
		var sfs := int(fs * 0.6)
		var sw := font.get_string_size(sublabel, HORIZONTAL_ALIGNMENT_CENTER, -1, sfs).x
		draw_string(font, Vector2(c.x - sw * 0.5, y + fs * 0.8), sublabel, HORIZONTAL_ALIGNMENT_LEFT, -1, sfs, Color(txt_col, 0.8))



# ---------------------------------------------------------------- simgeler

func _draw_icon(c: Vector2, col: Color) -> void:
	var r := radius * 0.5
	var font := ThemeDB.fallback_font
	var sub := ""
	var ic := c + Vector2(0, -radius * 0.12)       # simge biraz yukarıda, altında küçük yazı
	var dim := Color(col, col.a * 0.35)
	match icon:
		"turn_l", "turn_r":
			# Yatay halka (dönüş ekseni dikey); ok halkanın uzak kenarında: eşyanın önü oka doğru döner
			var rr := Vector2(r * 1.1, r * 0.48)
			_ring(ic, rr, dim)
			var a0 := deg_to_rad(205.0) if icon == "turn_r" else deg_to_rad(335.0)
			var a1 := deg_to_rad(335.0) if icon == "turn_r" else deg_to_rad(205.0)
			_curved_arrow(ic, rr, a0, a1, col)
			sub = "TURN"
		"tilt_f", "tilt_b":
			# Dikey dar halka (yan eksen); ok yukarı = üst yüz ileri, aşağı = geri
			var rr := Vector2(r * 0.5, r * 1.0)
			_ring(ic, rr, dim)
			var up := icon == "tilt_f"
			_curved_arrow(ic, rr, deg_to_rad(125.0) if up else deg_to_rad(235.0), deg_to_rad(235.0) if up else deg_to_rad(125.0), col)
			sub = "TILT"
		"roll_l", "roll_r":
			# Ekran düzleminde halka; saat yönü = sağa devir
			var cw := icon == "roll_r"
			var rr := Vector2(r * 0.78, r * 0.78)
			_ring(ic, rr, dim)
			_curved_arrow(ic, rr, deg_to_rad(200.0) if cw else deg_to_rad(340.0), deg_to_rad(340.0 + 90.0) if cw else deg_to_rad(200.0 - 90.0), col)
			sub = "ROLL"
		"gizmo":
			_draw_gizmo(c, col)
			sub = "RESET"
	if sub != "":
		var sfs := int(clampf(radius * 0.3, 10, 14))
		var sw := font.get_string_size(sub, HORIZONTAL_ALIGNMENT_CENTER, -1, sfs).x
		draw_string(font, Vector2(c.x - sw * 0.5, c.y + radius * 0.8), sub, HORIZONTAL_ALIGNMENT_LEFT, -1, sfs, Color(col, col.a * 0.85))


func _ring(c: Vector2, rr: Vector2, col: Color) -> void:
	var pts := PackedVector2Array()
	for i in 33:
		var a := TAU * float(i) / 32.0
		pts.append(c + Vector2(cos(a) * rr.x, sin(a) * rr.y))
	draw_polyline(pts, col, 2.0, true)


## Elips yayı boyunca ok: a0'dan a1'e (radyan, ekran açısı; y aşağı). Uçta ok başı.
func _curved_arrow(c: Vector2, rr: Vector2, a0: float, a1: float, col: Color) -> void:
	var pts := PackedVector2Array()
	var n := 18
	for i in n + 1:
		var a := lerpf(a0, a1, float(i) / n)
		pts.append(c + Vector2(cos(a) * rr.x, sin(a) * rr.y))
	draw_polyline(pts, col, 4.0, true)
	var tip := pts[n]
	var dir := (pts[n] - pts[n - 2]).normalized()
	var nrm := Vector2(-dir.y, dir.x)
	var hs := radius * 0.26
	draw_colored_polygon(PackedVector2Array([tip + dir * hs * 0.9, tip - dir * hs * 0.5 + nrm * hs * 0.75,
		tip - dir * hs * 0.5 - nrm * hs * 0.75]), col)


## Eşyanın duruşunu küçük 3B kutu olarak çiz (oyuncunun arkasından, hafif yukarıdan bakış).
## Ön yüz (hassas yüz) turuncu, üst yüz açık renkli.
func _draw_gizmo(c: Vector2, col: Color) -> void:
	var h := gizmo_half
	var view := Basis(Vector3.RIGHT, deg_to_rad(24.0)) * Basis(Vector3.UP, deg_to_rad(-28.0))
	var sc := radius * 0.6 / maxf(h.length(), 0.01)
	var corners: Array[Vector3] = []
	for i in 8:
		var v := Vector3(h.x * (1 if i & 1 else -1), h.y * (1 if i & 2 else -1), h.z * (1 if i & 4 else -1))
		corners.append(view * (gizmo_basis * v))
	# Yüzler: (köşe dizinleri, yerel normal)
	var faces := [
		[[0, 1, 3, 2], Vector3(0, 0, -1)],   # ön (−Z)
		[[4, 5, 7, 6], Vector3(0, 0, 1)],
		[[2, 3, 7, 6], Vector3(0, 1, 0)],    # üst
		[[0, 1, 5, 4], Vector3(0, -1, 0)],
		[[0, 2, 6, 4], Vector3(-1, 0, 0)],
		[[1, 3, 7, 5], Vector3(1, 0, 0)],
	]
	var order := []
	for f in faces:
		var dz := 0.0
		for idx: int in f[0]:
			dz += corners[idx].z
		order.append([dz, f])
	order.sort_custom(func(a, b): return a[0] < b[0])
	for e in order:
		var f: Array = e[1]
		var nview: Vector3 = view * (gizmo_basis * (f[1] as Vector3))
		if nview.z < -0.05:
			continue                       # arka yüz
		var poly := PackedVector2Array()
		for idx: int in f[0]:
			poly.append(c + Vector2(corners[idx].x, -corners[idx].y) * sc + Vector2(0, -radius * 0.12))
		var fc := Color(0.55, 0.68, 0.85, 0.9)
		if (f[1] as Vector3).z < -0.5:
			fc = Color(1.0, 0.55, 0.15, 0.95)       # ön yüz
		elif (f[1] as Vector3).y > 0.5:
			fc = Color(0.95, 0.95, 1.0, 0.8)        # üst
		draw_colored_polygon(poly, Color(fc, fc.a * col.a))
		poly.append(poly[0])
		draw_polyline(poly, Color(0.1, 0.1, 0.12, 0.8 * col.a), 1.5, true)
	# Ön yön oku (FRONT): kutu ön yüzü arkada kalsa da görünür
	var off := Vector2(0, -radius * 0.12)
	var f3 := view * (gizmo_basis * Vector3(0, 0, -(h.z + h.length() * 0.45)))
	var o3 := view * (gizmo_basis * Vector3(0, 0, -h.z))
	var a := c + Vector2(o3.x, -o3.y) * sc + off
	var b := c + Vector2(f3.x, -f3.y) * sc + off
	if a.distance_to(b) > 3.0:
		var dir := (b - a).normalized()
		var nrm := Vector2(-dir.y, dir.x)
		var orange := Color(1.0, 0.55, 0.15, col.a)
		draw_line(a, b, orange, 3.0, true)
		draw_colored_polygon(PackedVector2Array([b + dir * 6.0, b - dir * 2.0 + nrm * 5.0, b - dir * 2.0 - nrm * 5.0]), orange)
	else:
		draw_circle(a, 4.0, Color(1.0, 0.55, 0.15, col.a))
