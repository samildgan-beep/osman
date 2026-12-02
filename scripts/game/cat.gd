class_name Cat
extends AnimatableBody3D
## Merdivende/sahanlıkta gidip gelen kedi. Önü kapanınca bekler ve miyavlar,
## eşya çarparsa kaçar. Uzun süre önü kapalı kalırsa yolun diğer ucuna atlar
## (oyuncu asla kilitli kalmaz).
## Ezilme: eşya üstüne düşer/bastırırsa ya da kediye hızla çarpılırsa kedi yassılaşır,
## "MRRAOW!" diye bağırır, tüyleri uçuşur, başında yıldızlar döner; sonra kabarık kuyrukla kaçar.

signal squashed

const SQUASH_HIT_SPEED := 0.9   # m/s: bu hızla çarpılırsa ezilir
const SQUASH_PRESS := 0.25      # m/s: üstten bastırma / üstüne düşme
const SQUASH_COOLDOWN := 3.0
const FLAT_TIME := 0.38         # yassı kalma süresi

const SPEED := 0.45
const FLEE_SPEED := 1.4
const PAUSE_TIME := 1.4
const BLOCK_TELEPORT_TIME := 3.5

var _points: Array = []
var _target_idx := 1
var _pos := Vector3.ZERO
var _pause := 0.5
var _blocked_time := 0.0
var _flee_time := 0.0
var _meow_cd := 0.0
var _anim_t := 0.0
var _visual: Node3D
var _tail: Node3D
var _facing := Vector3.FORWARD
var _squash_t := -1.0       # >= 0: ezilme animasyonu sürüyor
var _squash_cd := 0.0
var _puff := 0.0            # kabarık kuyruk süresi
var _stars: Node3D
var squash_count := 0


func setup(points: Array) -> void:
	_points = points.duplicate()
	if _points.size() < 2:
		_points = [Vector3.ZERO, Vector3(0, 0, 1)]
	_pos = _points[0]


func _ready() -> void:
	sync_to_physics = true
	collision_layer = Config.LAYER_OBSTACLE
	collision_mask = Config.LAYER_PLAYER | Config.LAYER_ITEM
	add_to_group("cat")
	var cs := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = Vector3(0.24, 0.32, 0.52)
	cs.shape = bs
	cs.position = Vector3(0, 0.17, 0)
	add_child(cs)
	_build_visual()
	_facing = (_points[1] - _points[0]).normalized()
	_apply_transform()


func _build_visual() -> void:
	_visual = Node3D.new()
	add_child(_visual)
	var fur := StandardMaterial3D.new()
	fur.albedo_color = Color("e08a3c")
	fur.roughness = 0.9
	var dark := StandardMaterial3D.new()
	dark.albedo_color = Color("b3622a")
	var white := StandardMaterial3D.new()
	white.albedo_color = Color("f4efe6")
	_part(BoxMesh, Vector3(0.2, 0.17, 0.4), Vector3(0, 0.2, 0), fur)                  # gövde
	_part(BoxMesh, Vector3(0.17, 0.15, 0.15), Vector3(0, 0.33, -0.24), fur)           # kafa
	_part(BoxMesh, Vector3(0.05, 0.06, 0.03), Vector3(-0.055, 0.43, -0.25), dark)     # kulak
	_part(BoxMesh, Vector3(0.05, 0.06, 0.03), Vector3(0.055, 0.43, -0.25), dark)
	_part(BoxMesh, Vector3(0.1, 0.05, 0.02), Vector3(0, 0.3, -0.32), white)           # ağız
	for lx: float in [-0.07, 0.07]:
		for lz: float in [-0.14, 0.14]:
			_part(BoxMesh, Vector3(0.05, 0.12, 0.05), Vector3(lx, 0.06, lz), dark)
	_tail = Node3D.new()
	_tail.position = Vector3(0, 0.26, 0.2)
	_visual.add_child(_tail)
	var tail_mesh := MeshInstance3D.new()
	var tm := BoxMesh.new()
	tm.size = Vector3(0.04, 0.04, 0.26)
	tail_mesh.mesh = tm
	tail_mesh.position = Vector3(0, 0.06, 0.12)
	tail_mesh.rotation = Vector3(0.6, 0, 0)
	tail_mesh.material_override = fur
	_tail.add_child(tail_mesh)


func _part(mesh_class, size: Vector3, pos: Vector3, mat: Material) -> void:
	var mi := MeshInstance3D.new()
	var m = mesh_class.new()
	m.size = size
	mi.mesh = m
	mi.position = pos
	mi.material_override = mat
	_visual.add_child(mi)


func _physics_process(delta: float) -> void:
	_meow_cd = maxf(0.0, _meow_cd - delta)
	_squash_cd = maxf(0.0, _squash_cd - delta)
	_puff = maxf(0.0, _puff - delta)
	_anim_t += delta
	if _squash_t >= 0.0:
		_squash_t += delta
		if _squash_t > FLAT_TIME + 0.55:
			_squash_t = -1.0
	if _pause > 0.0:
		_pause -= delta
		_animate(false)
		return
	var target: Vector3 = _points[_target_idx]
	var to := target - _pos
	var dist := to.length()
	if dist < 0.02:
		_target_idx = 1 - _target_idx
		_pause = PAUSE_TIME if _flee_time <= 0.0 else 0.1
		return
	var speed := FLEE_SPEED if _flee_time > 0.0 else SPEED
	_flee_time = maxf(0.0, _flee_time - delta)
	var step := to / dist * minf(speed * delta, dist)
	var flat := Vector3(to.x, 0, to.z)
	if flat.length_squared() > 0.0001:
		_facing = flat.normalized()
	# Önü kapalı mı? (oyuncu veya eşya)
	var xf := _make_transform(_pos)
	if test_move(xf, step + step.normalized() * 0.05):
		_blocked_time += delta
		if _meow_cd <= 0.0:
			meow()
		if _blocked_time > BLOCK_TELEPORT_TIME:
			# Diğer uca atla
			_pos = _points[1 - _target_idx]
			_target_idx = 1 - _target_idx
			_blocked_time = 0.0
			_pause = 1.0
			_apply_transform()
		_animate(false)
		return
	_blocked_time = 0.0
	_pos += step
	_apply_transform()
	_animate(true)


func _make_transform(p: Vector3) -> Transform3D:
	var fwd := _facing
	var right := fwd.cross(Vector3.UP).normalized()
	if right.length_squared() < 0.5:
		right = Vector3.RIGHT
	# Kedinin yerel -Z'si ileri bakar
	return Transform3D(Basis(right, Vector3.UP, -fwd), p)


func _apply_transform() -> void:
	global_transform = _make_transform(_pos)


func _animate(walking: bool) -> void:
	if _visual == null:
		return
	var fleeing := _flee_time > 0.0
	_visual.position.y = absf(sin(_anim_t * (16.0 if fleeing else 10.0))) * (0.035 if fleeing else 0.02) if walking else 0.0
	_visual.scale = Vector3.ONE
	if _squash_t >= 0.0:
		var t := _squash_t
		if t < 0.08:
			# Ezilme: hızla yassılaşır
			var u := t / 0.08
			_visual.scale = Vector3(lerpf(1.0, 1.55, u), lerpf(1.0, 0.22, u), lerpf(1.0, 1.3, u))
		elif t < FLAT_TIME:
			# Yassı, titreyerek
			var j := sin(t * 70.0) * 0.04
			_visual.scale = Vector3(1.55 + j, 0.22, 1.3 - j)
		else:
			# Yay gibi geri şişer (aşar, oturur) ve zıplar
			var u2 := clampf((t - FLAT_TIME) / 0.55, 0.0, 1.0)
			var spring := 1.0 + exp(-u2 * 6.0) * cos(u2 * 14.0) * -0.75
			_visual.scale = Vector3(2.0 - spring, spring, 2.0 - spring).clamp(Vector3.ONE * 0.2, Vector3.ONE * 1.8)
			_visual.position.y = sin(PI * clampf(u2 * 1.6, 0.0, 1.0)) * 0.28
	if _tail != null:
		_tail.rotation.y = sin(_anim_t * (12.0 if fleeing else (6.0 if walking else 2.0))) * (0.25 if _puff > 0.0 else 0.5)
		# Korkunca kuyruk kabarır ve dikilir
		var pf := clampf(_puff, 0.0, 1.0) if (_squash_t < 0.0 or _squash_t > FLAT_TIME) else 0.0
		_tail.scale = Vector3.ONE * (1.0 + 1.3 * pf)
		_tail.rotation.x = -0.9 * pf
	if _stars != null and is_instance_valid(_stars):
		_stars.rotation.y = _anim_t * 7.0


func meow() -> void:
	_meow_cd = 2.5
	AudioManager.play("meow", -2.0, randf_range(0.9, 1.15), 0.5)


## Eşya veya oyuncu çarptığında çağrılır. strength: çarpma hızı (m/s),
## from_above: eşya kedinin üstüne bastırıyor/düşüyor.
func on_bumped(strength: float = 0.0, from_above: bool = false) -> void:
	if _squash_cd <= 0.0 and ((from_above and strength >= SQUASH_PRESS) or strength >= SQUASH_HIT_SPEED):
		squash()
		return
	if _meow_cd <= 0.5:
		meow()
	_flee_time = maxf(_flee_time, 2.0)
	if _squash_t < 0.0:
		_pause = 0.0


func is_squashed() -> bool:
	return _squash_t >= 0.0


## Ezilme: ses, yassılaşma, tüyler, yıldızlar, bağırış; sonra kaçış.
func squash() -> void:
	squash_count += 1
	_squash_cd = SQUASH_COOLDOWN
	_squash_t = 0.0
	_meow_cd = 2.5
	_pause = FLAT_TIME + 0.35          # yassı kalır, sonra fırlar
	_flee_time = 3.5
	_puff = 4.0
	_blocked_time = 0.0
	AudioManager.play("squish", 0.0, randf_range(0.95, 1.1), 0.2)
	AudioManager.play("yowl", 2.0, randf_range(0.95, 1.08), 0.3)
	Haptics.heavy()
	_spawn_fur()
	_spawn_stars()
	_spawn_shout()
	squashed.emit()


func _fx_parent() -> Node:
	return get_parent() if get_parent() != null else self


## Havaya saçılan tüy tutamları (turuncu ve beyaz), süzülerek düşüp kaybolur.
func _spawn_fur() -> void:
	var parent := _fx_parent()
	var cols := [Color("e08a3c"), Color("f4efe6"), Color("b3622a")]
	for i in 14:
		var mi := MeshInstance3D.new()
		var sm := SphereMesh.new()
		sm.radius = randf_range(0.018, 0.035)
		sm.height = sm.radius * 2.0
		sm.radial_segments = 6
		sm.rings = 3
		mi.mesh = sm
		var mat := StandardMaterial3D.new()
		mat.albedo_color = cols[i % cols.size()]
		mat.roughness = 1.0
		mi.material_override = mat
		mi.scale = Vector3(1.0, 0.6, 1.6)
		parent.add_child(mi)
		var start := global_position + Vector3(randf_range(-0.12, 0.12), 0.15, randf_range(-0.15, 0.15))
		mi.global_position = start
		var peak := start + Vector3(randf_range(-0.5, 0.5), randf_range(0.35, 0.75), randf_range(-0.5, 0.5))
		var land := Vector3(peak.x + randf_range(-0.2, 0.2), global_position.y + 0.02, peak.z + randf_range(-0.2, 0.2))
		var life := randf_range(0.9, 1.4)
		var tw := mi.create_tween()
		tw.tween_property(mi, "global_position", peak, life * 0.3).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
		tw.tween_property(mi, "global_position", land, life * 0.7).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN)
		tw.parallel().tween_property(mi, "rotation", Vector3(randf() * 6.0, randf() * 6.0, randf() * 6.0), life * 0.7)
		tw.tween_property(mi, "scale", Vector3.ZERO, 0.3)
		tw.tween_callback(mi.queue_free)


## Başın üstünde dönen sarı yıldızlar (sersemleme).
func _spawn_stars() -> void:
	if _stars != null and is_instance_valid(_stars):
		_stars.queue_free()
	_stars = Node3D.new()
	_stars.position = Vector3(0, 0.55, -0.2)
	add_child(_stars)
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = Color("ffd23f")
	for i in 4:
		var a := TAU * i / 4.0
		var st := MeshInstance3D.new()
		var pm := PrismMesh.new()
		pm.size = Vector3(0.07, 0.07, 0.02)
		st.mesh = pm
		st.material_override = mat
		st.position = Vector3(cos(a) * 0.16, 0.03 * sin(a * 2.0), sin(a) * 0.16)
		st.rotation = Vector3(0, -a, PI * 0.25 * i)
		_stars.add_child(st)
	var tw := _stars.create_tween()
	tw.tween_interval(1.8)
	tw.tween_property(_stars, "scale", Vector3.ZERO, 0.3)
	tw.tween_callback(_stars.queue_free)


## "MRRAOW!" yazısı fırlar ve kaybolur.
func _spawn_shout() -> void:
	var lb := Label3D.new()
	lb.text = ["MRRAOW!", "HSSS!", "MEOWCH!"][randi() % 3]
	lb.font_size = 72
	lb.pixel_size = 0.004
	lb.outline_size = 14
	lb.modulate = Color("ff6a2a")
	lb.outline_modulate = Color(0.1, 0.05, 0.02)
	lb.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	lb.no_depth_test = true
	_fx_parent().add_child(lb)
	lb.global_position = global_position + Vector3(0, 0.6, 0)
	var tw := lb.create_tween()
	tw.tween_property(lb, "global_position", lb.global_position + Vector3(0, 0.45, 0), 1.1).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	tw.parallel().tween_property(lb, "scale", Vector3.ONE * 1.25, 0.15)
	tw.parallel().tween_property(lb, "modulate:a", 0.0, 0.6).set_delay(0.6)
	tw.parallel().tween_property(lb, "outline_modulate:a", 0.0, 0.6).set_delay(0.6)
	tw.tween_callback(lb.queue_free)
