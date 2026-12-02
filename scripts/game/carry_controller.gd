class_name CarryController
extends Node
## Oyuncunun elindeki eşyanın tutuş açısını, yüksekliğini ve hedef konumunu yönetir.
## Eşya bir yere takılırsa oyuncunun hareketi geri alınır (Player tarafından).

var player: CharacterBody3D
var item: CarryItem
var hold_basis := Basis()
var lift := 0.0
var slope_comp := 0.0
var last_lag := 0.0
var rotated_total_deg := 0.0
var lift_used := false
var _pending_rot := Vector3.ZERO   # henüz uygulanmamış çevirme (yaw, pitch, roll derece): 90° adımlar, dev eşya
var _since_free_rot := 99.0        # serbest döndürme bırakılalı geçen süre (hizalama yardımı)
var _step_targets: Array[Basis] = []  # yön tuşu dokunuşlarının hedef duruşları (sırayla, hep tam hizalı)
const GIANT_HALF_DIAG := 1.5
var fine_mult := 1.0     # Player ayarlar: evin içinde eşya çevirme daha hassas


func is_holding() -> bool:
	return item != null and is_instance_valid(item) and item.is_held()


func grab(it: CarryItem) -> void:
	if it == null or not is_instance_valid(it):
		return
	item = it
	player.add_collision_exception_with(it)
	it.exclude_rids = [it.get_rid(), player.get_rid()]
	if it.is_back_carry():
		hold_basis = Basis()
	else:
		# Mevcut duruşu koru (en yakın 90°'ye yuvarlanmış yaw ile), böylece eşya alınırken savrulmaz.
		var rel := (player.global_basis.inverse() * it.global_basis).orthonormalized()
		hold_basis = _snap_basis(rel)
	lift = 0.0
	slope_comp = 0.0
	last_lag = 0.0
	_pending_rot = Vector3.ZERO
	_step_targets.clear()
	it.pick_up()


func release(gentle: bool, velocity: Vector3 = Vector3.ZERO) -> void:
	if item == null or not is_instance_valid(item):
		return
	_pending_rot = Vector3.ZERO
	_step_targets.clear()
	if gentle:
		item.put_down()
	else:
		item.drop(velocity)
	player.remove_collision_exception_with(item)
	item.exclude_rids = [item.get_rid()]


## Dönüşü 90°'lik eksenlere yaklaştırır (eşya alındığında düzgün tutulsun).
func _snap_basis(b: Basis) -> Basis:
	var axes := [Vector3.RIGHT, Vector3.LEFT, Vector3.UP, Vector3.DOWN, Vector3.BACK, Vector3.FORWARD]
	var x := _closest_axis(b.x, axes)
	var perp := []
	for a: Vector3 in axes:
		if absf(a.dot(x)) < 0.5:
			perp.append(a)
	var y := _closest_axis(b.y, perp)
	return Basis(x, y, x.cross(y))


func _closest_axis(v: Vector3, axes: Array) -> Vector3:
	var best: Vector3 = axes[0]
	var best_d := -2.0
	for a in axes:
		var d: float = v.dot(a)
		if d > best_d:
			best_d = d
			best = a
	return best


func save_state() -> Dictionary:
	return {"basis": hold_basis, "lift": lift}


func restore_rotation(st: Dictionary) -> void:
	_pending_rot = Vector3.ZERO   # takılan dönüş birikmesin (oyuncunun dönüşünü kilitlemesin)
	_step_targets.clear()
	hold_basis = st.basis


func restore_lift(st: Dictionary) -> void:
	lift = st.lift


## Girdiden döndürme ve kaldırma uygular.
func apply_input(input: InputState, delta: float) -> void:
	var px := input.take_rotate_px()
	var steps := input.take_rot_steps()   # eşya yokken basılan adımlar birikmesin
	if not is_holding():
		return
	if input.consume("reset_rotation"):
		hold_basis = Basis()
		_pending_rot = Vector3.ZERO
		_step_targets.clear()
		AudioManager.play("click", -6.0)
	var sens := float(GameState.get_setting("sensitivity"))
	var mult := (Config.PRECISE_MULT if input.precise else 1.0) * fine_mult
	var deg := px * Config.ROTATE_DEG_PER_PIXEL * sens * mult
	if bool(GameState.get_setting("invert_pitch")):
		deg.y = -deg.y                   # ters çevirme yalnızca kaydırmaya uygulanır (oklar anlamlıdır)
	var yaw := 0.0
	var pitch := 0.0
	var roll := 0.0
	if input.roll_mode:
		roll = deg.x
		pitch = deg.y
	else:
		yaw = deg.x
		pitch = deg.y
	var k := Config.KEY_ROTATE_DEG_PER_SEC * delta * mult
	var keys := (input.key_rotate + input.pad_rotate).clamp(-Vector3.ONE, Vector3.ONE)
	yaw += keys.x * k
	pitch += keys.y * k
	roll += keys.z * k
	var continuous := absf(yaw) + absf(pitch) + absf(roll) > 0.0001
	_since_free_rot = 0.0 if continuous else _since_free_rot + delta
	if continuous:
		_step_targets.clear()            # serbest döndürme başladı: oyuncu devraldı
	# Dev eşya yavaş döner: ucunun hızı ITEM_MAX_TIP_SPEED'i geçmez (yoksa eşya geride kalıp düşer).
	# Kaydırmanın fazlası atılmaz, sonraki karelerde tamamlanır. Normal eşyalar etkilenmez.
	if is_giant():
		_pending_rot += Vector3(yaw, pitch, roll)
		yaw = 0.0
		pitch = 0.0
		roll = 0.0
	# Yön tuşlarına dokunma: bir sonraki tam hizalı duruşa (≈90°) yumuşakça döner.
	# Eğik tutulan eşya da temiz bir açıya oturur; art arda dokunuşlar sıraya girer.
	if steps != Vector3.ZERO:
		_queue_step(steps)
	if _pending_rot != Vector3.ZERO:
		var lim := max_rotation_deg(delta) if is_giant() else Config.ROTATE_STEP_SPEED * delta * (0.45 if input.precise else 1.0)
		var total := absf(_pending_rot.x) + absf(_pending_rot.y) + absf(_pending_rot.z)
		var f := minf(1.0, lim / maxf(total, 0.0001))
		var d := _pending_rot * f
		yaw += d.x
		pitch += d.y
		roll += d.z
		_pending_rot -= d
		if _pending_rot.length() < 0.01:
			_pending_rot = Vector3.ZERO
	var before := hold_basis
	if yaw != 0.0:
		hold_basis = Basis(Vector3.UP, deg_to_rad(-yaw)) * hold_basis
	if pitch != 0.0:
		hold_basis = Basis(Vector3.RIGHT, deg_to_rad(pitch)) * hold_basis
	if roll != 0.0:
		hold_basis = Basis(Vector3.FORWARD, deg_to_rad(roll)) * hold_basis
	hold_basis = hold_basis.orthonormalized()
	_advance_step(delta, input.precise)
	# Hizalama yardımı: serbest döndürme bırakılınca 90°'lik bir duruşa birkaç derece yakınsa
	# tam hizaya oturur (kapıdan, merdivenden düz geçirmek kolaylaşır)
	if _pending_rot == Vector3.ZERO and _step_targets.is_empty() and _since_free_rot > 0.25 and _since_free_rot < 2.0 and not item.is_back_carry():
		var target := _snap_basis(hold_basis)
		var qa := hold_basis.get_rotation_quaternion()
		var qb := target.get_rotation_quaternion()
		var ang := qa.angle_to(qb)
		if ang > 0.002 and ang < deg_to_rad(Config.SNAP_ASSIST_DEG):
			hold_basis = Basis(qa.slerp(qb, minf(1.0, deg_to_rad(60.0) * delta / ang))).orthonormalized()
	if item.is_back_carry() and hold_basis.y.angle_to(Vector3.UP) > deg_to_rad(Config.BACK_ROT_LIMIT_DEG):
		hold_basis = before
		_step_targets.clear()
	rotated_total_deg += absf(yaw) + absf(pitch) + absf(roll)
	if input.lift != 0.0:
		lift_used = true
		lift = clampf(lift + input.lift * Config.LIFT_SPEED * (0.4 if input.precise else 1.0) * delta, Config.LIFT_MIN, Config.LIFT_MAX)


## Yön tuşu adımını sıraya koy: (yaw, pitch, roll) derece, oyuncuya göre.
func _queue_step(steps: Vector3) -> void:
	var base: Basis = _step_targets.back() if not _step_targets.is_empty() else hold_basis
	var r := Basis(Vector3.FORWARD, deg_to_rad(steps.z)) * Basis(Vector3.RIGHT, deg_to_rad(steps.y)) \
		* Basis(Vector3.UP, deg_to_rad(-steps.x))
	var tgt := _snap_basis(r * base)
	if item.is_back_carry() and tgt.y.angle_to(Vector3.UP) > deg_to_rad(Config.BACK_ROT_LIMIT_DEG):
		AudioManager.play("warn", -14.0, 1.2)   # sırttayken devrilemez
		return
	if _step_targets.size() >= 3:
		return                           # çok fazla birikmesin
	_step_targets.append(tgt)
	_since_free_rot = 99.0               # adım sonrası hizalama yardımı gerekmez


## Sıradaki hedef duruşa doğru sabit hızla (sonda yavaşlayarak) dön.
func _advance_step(delta: float, precise: bool) -> void:
	if _step_targets.is_empty():
		return
	var tgt: Basis = _step_targets[0]
	var q := (tgt * hold_basis.inverse()).orthonormalized().get_rotation_quaternion()
	if q.w < 0.0:
		q = -q
	var ang := q.get_angle()
	var lim := deg_to_rad(max_rotation_deg(delta) if is_giant() else Config.ROTATE_STEP_SPEED * delta * (0.45 if precise else 1.0))
	lim *= clampf(ang / deg_to_rad(25.0), 0.35, 1.0)          # sona doğru yumuşak yavaşlama
	if ang <= lim or ang < 0.002:
		hold_basis = tgt
		_step_targets.pop_front()
		rotated_total_deg += rad_to_deg(ang)
		return
	hold_basis = (Basis(q.get_axis().normalized(), lim) * hold_basis).orthonormalized()
	rotated_total_deg += rad_to_deg(lim)


## Yön tuşu adımı sürüyor mu (testler ve arayüz için).
func is_stepping() -> bool:
	return not _step_targets.is_empty()


## Dev eşya mı (fabrika bölümleri): çevirme hızı sınırlanır.
func is_giant() -> bool:
	return item != null and item.half.length() > GIANT_HALF_DIAG


## Bu karede eşyanın en fazla kaç derece dönebileceği (boyuna göre).
func max_rotation_deg(delta: float) -> float:
	if item == null:
		return 360.0
	return rad_to_deg(Config.ITEM_MAX_TIP_SPEED * delta / maxf(0.3, item.half.length()))


## Kaldıraç çarpanı: eşyanın ağırlık merkezi gövdeden ne kadar uzaksa taşımak o kadar yorar.
## Sırttaki eşya ve fabrikanın dev eşyaları (hep ucundan tutulur) için 1.
func leverage() -> float:
	if not is_holding() or item.is_back_carry() or is_giant():
		return 1.0
	var h := _local_hold()
	var local: Vector3 = h.local
	var dist := Vector2(local.x, local.z).length()
	var f := 1.0 + Config.LEVER_PER_M * maxf(0.0, dist - Config.LEVER_FREE_DIST) + Config.LEVER_LIFT_PER_M * maxf(0.0, lift)
	return clampf(f, 1.0, Config.LEVER_MAX)


func _local_hold() -> Dictionary:
	var hb := hold_basis.orthonormalized()
	if item.is_back_carry():
		# Sırttaki yük taşıyıcıyla birlikte öne yatar (taşıyıcı öne eğilir, yük sırta yaslanır)
		hb = Basis(Vector3.RIGHT, -Config.BACK_CARRY_TILT) * hb
	var ext := DamageModel.rotated_half_extents(hb, item.half)
	var local := Vector3.ZERO
	if item.is_back_carry():
		# Yük sırta yaslı: görünen gövdenin hemen arkasında (eşya ile oyuncu birbirine çarpmaz)
		local.z = ext.z + Config.BACK_CARRY_GAP
		local.y = maxf(1.05, ext.y + 0.25) + lift
	else:
		local.z = -(ext.z + Config.PLAYER_RADIUS + Config.HOLD_GAP)
		local.y = maxf(Config.HOLD_HEIGHT + lift, ext.y + 0.04)
	return {"basis": hb, "local": local}


func target_transform() -> Transform3D:
	var h := _local_hold()
	var pb := player.global_basis.orthonormalized()
	var local: Vector3 = h.local
	local.y += slope_comp
	return Transform3D(pb * h.basis, player.global_position + pb * local)


## Merdivende eşya eğime göre otomatik yükselir/alçalır.
func _update_slope_comp(delta: float) -> void:
	var target := 0.0
	if player.is_on_floor():
		var nrm: Vector3 = player.get_floor_normal()
		if nrm.y > 0.3 and nrm.y < 0.995:
			var h := _local_hold()
			var local: Vector3 = h.local
			var dir := player.global_basis * Vector3(0, 0, signf(local.z))
			dir.y = 0.0
			if dir.length_squared() > 0.0001:
				dir = dir.normalized()
				var rise := -nrm.dot(dir) / nrm.y
				target = clampf(rise * absf(local.z), -0.7, 0.9)
		# İleriye bakış: eşyanın altında basamak varsa (oyuncu henüz düz zemindeyken bile)
		# eşya önceden yükselir; alt kenarı basamağa takılmaz.
		if not item.is_back_carry():
			target = maxf(target, _ground_lift())
	slope_comp = lerpf(slope_comp, target, 1.0 - exp(-6.0 * delta))


## Eşyanın altındaki en yüksek zemin (basamak) için gereken yükselme; yoksa 0.
func _ground_lift() -> float:
	if item == null:
		return 0.0
	var h := _local_hold()
	var local: Vector3 = h.local
	var ext := DamageModel.rotated_half_extents(h.basis, item.half)
	var pb := player.global_basis.orthonormalized()
	var feet: float = player.global_position.y
	# Yükseltmesiz hedef dönüşüm: eşyanın her noktadaki gerçek alt yüzeyi buradan hesaplanır
	# (eğik tutulan eşyanın yüksekteki ucu gereksiz yere tavana itilmesin).
	var xf := Transform3D(pb * h.basis, player.global_position + pb * local)
	var center: Vector3 = xf.origin
	var space := player.get_world_3d().direct_space_state
	var along := pb.z
	var across := pb.x
	var need := 0.0
	var any_step := false
	# Eşyanın boyunca ve iki ucunun 35 cm ötesinde (bir sonraki basamağın rıhtına takılmasın)
	for k: float in [-1.0, -0.5, 0.0, 0.5, 1.0, 1.5, -1.5]:
		for s: float in [-0.8, 0.0, 0.8]:
			var reach := k * ext.z if absf(k) <= 1.0 else signf(k) * (ext.z + 0.35)
			var p := center + along * reach + across * (s * ext.x)
			var pu := center + along * (clampf(k, -1.0, 1.0) * ext.z * 0.97) + across * (s * ext.x * 0.97)
			var under := _underside(xf, Vector3(pu.x, feet - 5.0, pu.z))
			if is_nan(under):
				continue
			# Işın basamakların üstünden başlar (eşya alçaktayken bir sonraki basamağın içinden
			# başlarsa onu göremez); tavan ve lambaların altında kalır.
			var top := maxf(under + 0.6, feet + 1.9)
			var q := PhysicsRayQueryParameters3D.create(Vector3(p.x, top, p.z), Vector3(p.x, feet - 0.3, p.z), Config.LAYER_STEPS | Config.LAYER_WORLD, [item.get_rid(), player.get_rid()])
			var hit := space.intersect_ray(q)
			if hit.is_empty():
				continue
			var gy := float(hit.position.y)
			if gy < feet + 0.05:
				continue
			any_step = true
			need = maxf(need, gy + 0.1 - under)
	if not any_step:
		return 0.0
	return clampf(need, 0.0, 0.9)


## Dikey çizginin (aşağıdan yukarı) dönmüş kutuya giriş yüksekliği: o noktadaki alt yüzey.
## Çizgi kutuyu kesmiyorsa NAN.
func _underside(xf: Transform3D, from: Vector3) -> float:
	var inv := xf.affine_inverse()
	var o: Vector3 = inv * from
	var d: Vector3 = (inv.basis * Vector3.UP).normalized()
	var tmin := -INF
	var tmax := INF
	for i in 3:
		var hi: float = item.half[i]
		if absf(d[i]) < 0.000001:
			if absf(o[i]) > hi:
				return NAN
			continue
		var t1 := (-hi - o[i]) / d[i]
		var t2 := (hi - o[i]) / d[i]
		tmin = maxf(tmin, minf(t1, t2))
		tmax = minf(tmax, maxf(t1, t2))
	if tmin > tmax:
		return NAN
	return from.y + tmin


## Eşyayı hedefe doğru hareket ettirir. Sonuç: {"lag", "rot_blocked"}
func follow(delta: float) -> Dictionary:
	if not is_holding():
		return {"lag": 0.0, "rot_blocked": false}
	_update_slope_comp(delta)
	var res := item.follow(target_transform(), delta)
	return res


## Ellerin eşyayı tuttuğu iki nokta (dünya koordinatı): [sol, sağ].
## Dar eşya yanlardan, geniş eşya (koltuk, TV) yakın kenarının altından, sırttaki eşya
## omuz üstünden kavranır. Eşyanın gerçek konumu kullanılır: eller eşyayla birlikte hareket eder.
func grip_points() -> Array:
	var c := item.global_position
	var pb := player.global_basis.orthonormalized()
	var right := pb.x
	var fwd := -pb.z
	var ext := DamageModel.rotated_half_extents((pb.inverse() * item.global_basis).orthonormalized(), item.half)
	if item.is_back_carry():
		# Sırttaki eşya oyuncunun arkasında: yakın yüz oyuncuya (ileri) bakar
		# Eller omuz hizasında geriye uzanır, yükü askı tutar gibi kavrar (dirsekler önde)
		var near := c + fwd * ext.z
		var y := minf(player.global_position.y + 1.45, c.y + ext.y - 0.05)
		var p := Vector3(near.x, y, near.z)
		return [p - right * 0.17, p + right * 0.17]
	var w := ext.x
	if w <= 0.34:
		# Yanlardan kavra (oyuncuya biraz yakın)
		var mid := c - fwd * (ext.z * 0.25)
		return [mid - right * (w + 0.015), mid + right * (w + 0.015)]
	# Geniş eşya: yakın kenarın altından tut
	var base := c - fwd * (ext.z - 0.05) - Vector3.UP * (ext.y * 0.7)
	# Dev eşya: eller insan boyunda kalır (eşya yukarı doğru uzanır)
	base.y = minf(base.y, player.global_position.y + 1.45)
	return [base - right * 0.28, base + right * 0.28]


## Eşyanın şu anki hedefe uzaklığı.
func current_lag() -> float:
	if not is_holding():
		return 0.0
	return item.global_position.distance_to(target_transform().origin)


func in_grace() -> bool:
	return is_holding() and item.grace > 0.0
