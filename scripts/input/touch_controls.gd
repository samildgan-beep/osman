class_name TouchControls
extends Control
## Ekran üstü dokunmatik kontroller.
## Sol alan: dinamik sanal joystick (parmağın değdiği yerde belirir).
## Sağ alan: tek parmak = eşyayı döndür (eşya yoksa kamera), iki parmak = kamera döndür + sıkıştır.
## Düğmeler: AL/BIRAK, MOLA, KALDIR, İNDİR, HASSAS, kamera ve duraklat.
## Eşya elde iken yön tuşu takımı: çevir (sağa/sola), yatır (öne/arkaya), devir (sağa/sola);
## dokun = 90° adım (yumuşak), basılı tut = serbest akıcı dönüş. Ortada eşyanın duruşunu gösteren
## 3B gösterge (dokun = düzelt). ROLL: tek parmak kaydırmayı devirme eksenine geçirir.

## Yön tuşları: kimlik → (eksen, yön). Eksen 0 çevir (sağa +), 1 yatır (arkaya +), 2 devir (sağa +)
const ROT_KEYS := {
	"rot_turn_l": [0, -1.0], "rot_turn_r": [0, 1.0],
	"rot_tilt_f": [1, -1.0], "rot_tilt_b": [1, 1.0],
	"rot_roll_l": [2, -1.0], "rot_roll_r": [2, 1.0],
}

const PAD_OFFSETS := {
	"reset": Vector2(0, 0),
	"rot_turn_l": Vector2(-70, 0), "rot_turn_r": Vector2(70, 0),
	"rot_tilt_f": Vector2(0, -70), "rot_tilt_b": Vector2(0, 70),
	"rot_roll_l": Vector2(-70, -70), "rot_roll_r": Vector2(70, -70),
	"mode": Vector2(70, 70),
}

const JOY_RADIUS := 72.0
const JOY_ZONE := 0.45   # ekranın sol %45'i joystick alanı

var state: InputState
var holding := false

var buttons: Dictionary = {}
var _joy_index := -1
var _joy_base := Vector2.ZERO
var _joy_knob := Vector2.ZERO
var _right_touches: Dictionary = {}     # index -> pozisyon
var _pinch_prev := -1.0
var _centroid_prev := Vector2.ZERO
var _left_handed := false


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_make_button("interact", "GRAB", "tap", 62.0)
	_make_button("rest", "REST", "tap", 38.0)
	_make_button("lift_up", "LIFT", "hold", 38.0)
	_make_button("lift_down", "LOWER", "hold", 38.0)
	_make_button("precise", "FINE", "hold", 40.0)
	_make_button("mode", "ROLL", "toggle", 31.0)
	_make_button("reset", "RESET", "tap", 34.0)
	buttons.reset.icon = "gizmo"
	for id: String in ROT_KEYS:
		_make_button(id, "", "hold", 31.0)
		buttons[id].icon = {"rot_turn_l": "turn_l", "rot_turn_r": "turn_r", "rot_tilt_f": "tilt_f",
			"rot_tilt_b": "tilt_b", "rot_roll_l": "roll_l", "rot_roll_r": "roll_r"}[id]
		buttons[id].accent = Color(0.45, 0.8, 1.0)
	_make_button("cam_back", "BACK", "tap", 30.0)
	_make_button("cam_top", "TOP", "tap", 30.0)
	_make_button("cam_side", "SIDE", "tap", 30.0)
	_make_button("pause", "II", "tap", 30.0)
	_make_button("look", "LOOK", "toggle", 32.0)
	_make_button("fpv", "1P", "toggle", 30.0)
	buttons.fpv.sublabel = "eyes"
	buttons.fpv.accent = Color(1.0, 0.6, 0.25)
	buttons.fpv.toggled_state.connect(func(_on: bool): state.press("cam_first"))
	buttons.interact.accent = Color(0.35, 0.85, 0.45)
	buttons.mode.sublabel = "swipe"
	buttons.interact.tapped.connect(func(): state.press("interact"))
	buttons.rest.tapped.connect(func(): state.press("rest"))
	buttons.reset.tapped.connect(func(): state.press("reset_rotation"))
	buttons.cam_back.tapped.connect(func(): state.press("cam_back"))
	buttons.cam_top.tapped.connect(func(): state.press("cam_top"))
	buttons.cam_side.tapped.connect(func(): state.press("cam_side"))
	buttons.pause.tapped.connect(func(): state.press("pause"))
	buttons.mode.toggled_state.connect(func(on: bool): state.roll_mode = on)
	buttons.look.accent = Color(0.4, 0.75, 1.0)
	buttons.look.toggled_state.connect(func(on: bool): state.look_mode = on)
	_left_handed = bool(GameState.get_setting("left_handed"))
	GameState.settings_changed.connect(_on_settings_changed)
	resized.connect(_layout)
	_layout()


func _on_settings_changed() -> void:
	var lh := bool(GameState.get_setting("left_handed"))
	if lh != _left_handed:
		_left_handed = lh
		_layout()


func _make_button(id: String, text: String, mode: String, r: float) -> void:
	var b := TouchButton.new(text, mode, r)
	b.name = "Btn_" + id
	add_child(b)
	buttons[id] = b


func _layout() -> void:
	var W := size.x
	var H := size.y
	if W <= 0.0 or H <= 0.0:
		return
	var pos := {
		"interact": Vector2(W - 125, H - 125),
		"precise": Vector2(W - 125, H - 268),
		"lift_up": Vector2(W - 262, H - 262),
		"lift_down": Vector2(W - 262, H - 168),
		"rest": Vector2(W - 262, H - 72),
		"cam_back": Vector2(W - 205, 62),
		"cam_top": Vector2(W - 135, 62),
		"cam_side": Vector2(W - 65, 62),
		"pause": Vector2(W - 290, 62),
		"look": Vector2(W - 365, 62),
		"fpv": Vector2(W - 440, 62),
	}
	for id in pos:
		var p: Vector2 = pos[id]
		if _left_handed and not id.begins_with("cam_") and id != "pause" and id != "look" and id != "fpv":
			p.x = W - p.x
		pos[id] = p
	# Yön tuşu takımı (artı biçimi + üst köşelerde devirme), ortada duruş göstergesi.
	# Sol el düzeninde yalnızca takımın yeri aynalanır; sağ/sol okların anlamı korunur.
	var pc := Vector2(W - 450, H - 150)
	if _left_handed:
		pc.x = W - pc.x
	for id: String in PAD_OFFSETS:
		pos[id] = pc + PAD_OFFSETS[id]
	for id in buttons:
		var b: TouchButton = buttons[id]
		b.position = (pos[id] as Vector2) - b.size * 0.5


func set_holding(v: bool) -> void:
	holding = v
	for id: String in ["lift_up", "lift_down", "precise", "mode", "reset"]:
		buttons[id].set_enabled(v)
	# Yön tuşu takımı yalnızca eşya elde iken görünür
	for id: String in ROT_KEYS:
		buttons[id].visible = v
		buttons[id].set_enabled(v)
	if not v:
		_rot_hold.clear()
		if state != null:
			state.pad_rotate = Vector3.ZERO
	buttons.reset.visible = v
	buttons.mode.visible = v
	if state != null and state.look_mode:
		for id: String in ["lift_up", "lift_down"]:
			buttons[id].set_enabled(true)


func set_interact(text: String, enabled: bool) -> void:
	var b: TouchButton = buttons.interact
	b.set_label(text if text != "" else "GRAB")
	b.set_enabled(enabled)


func highlight(id: String, on: bool) -> void:
	if buttons.has(id):
		buttons[id].highlight = on
		buttons[id].queue_redraw()


var _laid_size := Vector2.ZERO


var _rot_hold := {}       # yön tuşu → basılı kalma süresi


## Yön tuşları: kısa dokunuş 90° adım, uzun basış serbest dönüş (bırakınca hizalama yardımı).
func _update_rot_keys(delta: float) -> void:
	var cont := Vector3.ZERO
	for id: String in ROT_KEYS:
		var b: TouchButton = buttons[id]
		var axis: int = ROT_KEYS[id][0]
		var sgn: float = ROT_KEYS[id][1]
		if b.is_down:
			_rot_hold[id] = float(_rot_hold.get(id, 0.0)) + delta
			if float(_rot_hold[id]) > Config.ROTATE_HOLD_DELAY:
				cont[axis] += sgn
		elif _rot_hold.has(id):
			if float(_rot_hold[id]) <= Config.ROTATE_HOLD_DELAY:
				state.step_rotation(axis, sgn)
				AudioManager.play("click", -12.0, 1.0 + 0.1 * axis, 0.03)
			_rot_hold.erase(id)
	state.pad_rotate = cont


## Duruş göstergesini güncelle (Game her karede çağırır).
func set_item_pose(b: Basis, half: Vector3) -> void:
	var g: TouchButton = buttons.reset
	if not g.gizmo_basis.is_equal_approx(b) or not g.gizmo_half.is_equal_approx(half):
		g.gizmo_basis = b
		g.gizmo_half = half
		g.queue_redraw()


func _process(_delta: float) -> void:
	# Boyut sonradan belli olur / ekran döner: düğmeleri yeniden yerleştir
	if size != _laid_size and size.x > 0.0 and size.y > 0.0:
		_laid_size = size
		_layout()
		queue_redraw()
	if state == null:
		return
	# Basılı tutulan düğmeler
	var lift := 0.0
	if buttons.lift_up.is_down:
		lift += 1.0
	if buttons.lift_down.is_down:
		lift -= 1.0
	state.lift = lift
	state.precise = buttons.precise.is_down
	_update_rot_keys(_delta)
	if _joy_index >= 0:
		var d := (_joy_knob - _joy_base) / JOY_RADIUS
		state.move = Vector2(d.x, -d.y).limit_length(1.0)


func _input(event: InputEvent) -> void:
	if state == null or not is_visible_in_tree():
		return
	if event is InputEventScreenTouch:
		_on_touch(event as InputEventScreenTouch)
	elif event is InputEventScreenDrag:
		_on_drag(event as InputEventScreenDrag)


func _on_touch(e: InputEventScreenTouch) -> void:
	var p := e.position
	if e.pressed:
		# Önce düğmeler
		for id in buttons:
			var b: TouchButton = buttons[id]
			if b.touch_index == -1 and b.enabled and b.contains(p):
				b.touch_down(e.index)
				return
		var in_joy_zone := p.x < size.x * JOY_ZONE if not _left_handed else p.x > size.x * (1.0 - JOY_ZONE)
		if in_joy_zone and _joy_index == -1:
			_joy_index = e.index
			_joy_base = Vector2(clampf(p.x, JOY_RADIUS + 20, size.x - JOY_RADIUS - 20), clampf(p.y, JOY_RADIUS + 20, size.y - JOY_RADIUS - 20))
			_joy_knob = p
			queue_redraw()
			return
		_right_touches[e.index] = p
		_reset_gesture()
	else:
		for id in buttons:
			var b: TouchButton = buttons[id]
			if b.touch_index == e.index:
				b.touch_up()
				return
		if e.index == _joy_index:
			_joy_index = -1
			state.move = Vector2.ZERO
			queue_redraw()
			return
		if _right_touches.has(e.index):
			_right_touches.erase(e.index)
			_reset_gesture()


func _on_drag(e: InputEventScreenDrag) -> void:
	if e.index == _joy_index:
		var off := e.position - _joy_base
		_joy_knob = _joy_base + off.limit_length(JOY_RADIUS)
		# Parmak çok uzağa giderse taban takip eder (rahat kullanım)
		if off.length() > JOY_RADIUS * 1.6:
			_joy_base = e.position - off.normalized() * JOY_RADIUS * 1.6
		queue_redraw()
		return
	if not _right_touches.has(e.index):
		return
	var prev: Vector2 = _right_touches[e.index]
	_right_touches[e.index] = e.position
	if _right_touches.size() == 1:
		var rel := e.position - prev
		if holding and not state.look_mode:
			state.rotate_px += rel
		else:
			state.cam_orbit_px += rel
	else:
		var keys := _right_touches.keys()
		var a: Vector2 = _right_touches[keys[0]]
		var b: Vector2 = _right_touches[keys[1]]
		var centroid := (a + b) * 0.5
		var d := a.distance_to(b)
		if _pinch_prev > 0.0:
			var cd := centroid - _centroid_prev
			if state.look_mode:
				# Serbest bakışta iki parmak yukarı/aşağı: kamerayı yükselt/alçalt
				state.cam_orbit_px.x += cd.x
				state.cam_rise += -cd.y * 0.02
			else:
				state.cam_orbit_px += cd
			state.cam_zoom += (d - _pinch_prev) * Config.CAM_PINCH_FACTOR
		_pinch_prev = d
		_centroid_prev = centroid


func _reset_gesture() -> void:
	_pinch_prev = -1.0
	if _right_touches.size() >= 2:
		var keys := _right_touches.keys()
		var a: Vector2 = _right_touches[keys[0]]
		var b: Vector2 = _right_touches[keys[1]]
		_pinch_prev = a.distance_to(b)
		_centroid_prev = (a + b) * 0.5


## Tüm dokunuşları bırak (uygulama arka plana geçince, duraklatınca).
func release_all() -> void:
	_joy_index = -1
	_right_touches.clear()
	for id in buttons:
		buttons[id].touch_up()
	_rot_hold.clear()
	if state != null:
		state.move = Vector2.ZERO
		state.lift = 0.0
		state.precise = false
		state.pad_rotate = Vector3.ZERO
	queue_redraw()


func _notification(what: int) -> void:
	if what == NOTIFICATION_APPLICATION_FOCUS_OUT or what == NOTIFICATION_APPLICATION_PAUSED:
		release_all()


func _draw() -> void:
	# Joystick
	if _joy_index >= 0:
		draw_circle(_joy_base, JOY_RADIUS, Color(0.1, 0.12, 0.16, 0.35))
		draw_arc(_joy_base, JOY_RADIUS, 0, TAU, 48, Color(1, 1, 1, 0.45), 3.0, true)
		draw_circle(_joy_knob, 34.0, Color(1, 1, 1, 0.6))
	else:
		# Joystick ipucu
		var hint := Vector2(150, size.y - 150)
		if _left_handed:
			hint.x = size.x - 150
		draw_arc(hint, JOY_RADIUS, 0, TAU, 48, Color(1, 1, 1, 0.18), 2.0, true)
		draw_circle(hint, 30.0, Color(1, 1, 1, 0.15))


## Serbest bakış düğmesini dış durumla eşitle (klavyeden açılınca vb.)
func set_first_person(on: bool) -> void:
	var b: TouchButton = buttons.fpv
	if b.toggled != on:
		b.toggled = on
		b.queue_redraw()


func set_look(on: bool) -> void:
	var b: TouchButton = buttons.look
	if b.toggled != on:
		b.toggled = on
		b.queue_redraw()
	# Serbest bakışta LIFT/LOWER kamerayı yükseltip alçaltır (eşya elde olmasa da)
	for id: String in ["lift_up", "lift_down"]:
		buttons[id].set_enabled(on or holding)


func joystick_active() -> bool:
	return _joy_index >= 0
