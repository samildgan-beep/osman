extends Node
## Otomatik testler. Çalıştırma:
##   godot --headless --path . res://tests/run_tests.tscn
## Çıkış kodu 0 = tüm testler geçti, 1 = hata var. Kayıt dosyanıza dokunmaz.

var _passed := 0
var _failed := 0
var _section := ""


func _ready() -> void:
	GameState.persist = false
	var backup := GameState.to_dict()
	_test_damage_model()
	_test_item_db()
	_test_level_db()
	_test_save_sanitize()
	_test_save_files()
	await _test_level_builds()
	await _test_gameplay_smoke()
	await _test_free_look()
	await _test_stairs_no_phantom_damage()
	await _test_crush()
	await _test_spot_placement()
	await _test_home_speed()
	await _test_first_person()
	await _test_leverage()
	await _test_rotation_pad()
	await _test_cat_squash()
	await _test_gait()
	await _test_women()
	await _test_stair_entry()
	await _test_entrance_pass()
	await _test_factory_gate()
	await _test_factory_maze()
	for fid in [16, 17, 18, 19, 20]:
		await _test_factory_autopilot(fid)
	await _test_audio()
	GameState.from_dict(backup)
	print("")
	print("==== SONUÇ: %d geçti, %d başarısız ====" % [_passed, _failed])
	get_tree().quit(1 if _failed > 0 else 0)


func section(name: String) -> void:
	_section = name
	print("\n--- %s ---" % name)


func check(cond: bool, msg: String) -> void:
	if cond:
		_passed += 1
	else:
		_failed += 1
		printerr("  BAŞARISIZ [%s]: %s" % [_section, msg])


func near(a: float, b: float, eps: float = 0.001) -> bool:
	return absf(a - b) <= eps


# ---------------------------------------------------------------- birim testleri

func _test_damage_model() -> void:
	section("Hasar modeli")
	check(DamageModel.impact_damage(0.1, 1.0) == 0.0, "eşik altı çarpma hasarsız olmalı")
	check(DamageModel.impact_damage(Config.IMPACT_THRESHOLD, 1.0) == 0.0, "tam eşikte hasar yok")
	var d1 := DamageModel.impact_damage(1.0, 1.0)
	var d2 := DamageModel.impact_damage(2.0, 1.0)
	check(d1 > 0.0 and d2 > d1, "sert çarpma daha çok hasar vermeli")
	check(DamageModel.impact_damage(100.0, 5.0, 5.0) <= Config.IMPACT_MAX_DAMAGE, "tek çarpma üst sınırı")
	check(DamageModel.impact_damage(NAN, 1.0) == 0.0, "NaN hız güvenli")
	check(near(DamageModel.impact_damage(1.0, 1.0, 2.0), d1 * 2.0), "hassas yüz çarpanı")
	var half := Vector3(0.5, 0.3, 0.1)
	check(DamageModel.face_from_local(Vector3(0, 0, -0.1), half) == "front", "-Z ön yüz")
	check(DamageModel.face_from_local(Vector3(0, 0, 0.1), half) == "back", "+Z arka yüz")
	check(DamageModel.face_from_local(Vector3(0.5, 0, 0), half) == "right", "+X sağ")
	check(DamageModel.face_from_local(Vector3(-0.5, 0, 0), half) == "left", "-X sol")
	check(DamageModel.face_from_local(Vector3(0, 0.3, 0), half) == "top", "+Y üst")
	check(DamageModel.face_from_local(Vector3(0, -0.3, 0), half) == "bottom", "-Y alt")
	check(DamageModel.stars(100.0, 10.0, 60.0) == 3, "3 yıldız")
	check(DamageModel.stars(70.0, 10.0, 60.0) == 2, "2 yıldız (sağlamlık)")
	check(DamageModel.stars(95.0, 80.0, 60.0) == 2, "2 yıldız (süre)")
	check(DamageModel.stars(95.0, 200.0, 60.0) == 1, "1 yıldız")
	check(DamageModel.stars(0.0, 10.0, 60.0) == 0, "kırık eşya 0 yıldız")
	var ext := DamageModel.rotated_half_extents(Basis(Vector3.UP, PI * 0.5), Vector3(1, 2, 3))
	check(near(ext.x, 3.0) and near(ext.y, 2.0) and near(ext.z, 1.0), "90° dönmüş kutu uzunlukları")
	check(DamageModel.carry_speed_mult(200.0, true, true) >= Config.MIN_CARRY_SPEED_MULT * Config.BACK_CARRY_SPEED_MULT * Config.STAIR_SPEED_MULT - 0.001, "hız alt sınırı")
	check(DamageModel.stamina_rate(true, 60.0, true, true) < DamageModel.stamina_rate(true, 60.0, true, false), "merdivende daha çok yorulur")
	check(DamageModel.stamina_rate(false, 60.0, false, false) > 0.0, "dinlenince dolar")
	check(DamageModel.format_time(65.25) == "1:05.2", "süre biçimi")


func _test_item_db() -> void:
	section("Eşya verisi")
	check(ItemDB.errors.is_empty(), "items.json hatasız olmalı: %s" % str(ItemDB.errors))
	for id: String in ["kutu", "buyuk_kutu", "tv", "buyuk_tv", "sehpa", "koltuk", "gardirop", "camasir", "buzdolabi"]:
		check(ItemDB.has_item(id), "eşya var: " + id)
	check(ItemDB.get_item("buzdolabi").carry == "back", "buzdolabı sırtta")
	check(ItemDB.get_item("yok_boyle_bir_sey").id == "kutu", "bilinmeyen eşya koliye düşer")
	var bad := ItemDB.sanitize_item({"id": "x", "size": ["a", 2, 3], "weight": "çok", "fragile_faces": {"uçan": 2}})
	check(bad.size == Vector3(0.5, 0.5, 0.5), "bozuk boyut varsayılana döner")
	check(bad.weight == 10.0, "bozuk ağırlık varsayılana döner")
	check(bad.fragile_faces.is_empty(), "geçersiz yüz atılır")
	check(ItemDB.sanitize_item({}).is_empty(), "id'siz kayıt reddedilir")


func _test_level_db() -> void:
	section("Bölüm verisi")
	check(LevelDB.errors.is_empty(), "levels.json hatasız olmalı: %s" % str(LevelDB.errors))
	check(LevelDB.count() == 20, "20 bölüm")
	var goals := {}
	for L in LevelDB.all_levels():
		goals[str(L.goal)] = true
	check(goals.has("door") and goals.has("room") and goals.has("spot"), "üç hedef türü de kullanılıyor")
	check(LevelDB.get_level(13).item == "camasir" and LevelDB.get_level(13).goal == "spot", "çamaşır makinesi yerleştirme bölümü")
	check(LevelDB.get_level(1).building == "turkish", "oyun eski Türk apartmanında başlıyor")
	var lb := LevelBuilder.new()
	lb.L = LevelDB.get_level(1)
	check(not lb._is_big_item(), "küçük eşyada kurye motosikleti")
	for big_id in [7, 11, 13, 15]:
		lb.L = LevelDB.get_level(big_id)
		check(lb._is_big_item(), "bölüm %d: büyük eşyada kamyonet" % big_id)
	for L in LevelDB.all_levels():
		if int(L.id) > 5:
			check(str(L.goal) == "spot", "bölüm %d: 5. bölümden sonra eve girip eşya yerine konur" % int(L.id))
	check(LevelDB.get_level(7).building == "modern", "modern apartman da kullanılıyor")
	# 16–20: absürt fabrika; eşya oyuncu boyunun 5 / 7 / 10 katı
	var factors := {16: 5.0, 17: 7.0, 18: 7.0, 19: 10.0, 20: 10.0}
	for fid: int in factors:
		var FL := LevelDB.get_level(fid)
		var fit := ItemDB.get_item(str(FL.item))
		var fsz: Vector3 = fit.size
		check(FL.building == "factory", "bölüm %d fabrikada" % fid)
		check(maxf(fsz.x, maxf(fsz.y, fsz.z)) >= 1.8 * float(factors[fid]) - 0.01, "bölüm %d: eşya boyunun %d katı" % [fid, int(factors[fid])])
	check(LevelDB.get_level(15).item == "buzdolabi", "buzdolabı apartmanın son bölümünde")
	for L in LevelDB.all_levels():
		var id := int(L.id)
		var item := ItemDB.get_item(str(L.item))
		var dims := [item.size.x, item.size.y, item.size.z]
		dims.sort()
		if L.building == "factory":
			var fc: Dictionary = L.factory
			var g2: Vector2 = fc.gate
			check(dims[0] < g2.x - 0.5 and dims[1] < g2.y - 0.5, "bölüm %d: dev eşya uygun açıyla kapıdan geçebilir" % id)
			check(dims[2] < float(fc.height) - 2.0, "bölüm %d: dev eşya salonda dik durabilir" % id)
			continue
		# Eşyanın en küçük kesiti kapılardan geçebilmeli (en uygun açıyla).
		check(dims[0] < L.apt_door.x - 0.02 and dims[1] < L.apt_door.y, "bölüm %d: eşya daire kapısından geçebilmeli" % id)
		check(dims[0] < L.room.door.x - 0.02 and dims[1] < L.room.door.y, "bölüm %d: eşya oda kapısından geçebilmeli" % id)
		check(dims[0] < L.entrance.x - 0.02, "bölüm %d: eşya girişten geçebilmeli" % id)
		check(dims[0] < L.stair_width - 0.1, "bölüm %d: eşya merdivene sığmalı" % id)
		check(L.ceiling >= 1.95, "bölüm %d: tavan oyuncuya yetmeli" % id)
		check(L.apt_door.x <= L.landing - 0.2 + 0.001, "bölüm %d: kapı sahanlığa sığmalı" % id)
		check(L.par_time > 0.0, "bölüm %d: hedef süre" % id)
	var s := LevelDB.sanitize_level({"floors": 99, "ceiling": 0.5, "item": "uzay_gemisi", "corridor": {"turn": "çapraz"}, "obstacles": [{"type": "ejderha", "at": "hall"}]}, 1)
	check(s.floors == 6, "kat sınırı")
	check(s.ceiling >= 1.95, "tavan alt sınırı")
	check(s.item == "kutu", "bilinmeyen eşya")
	check(s.corridor.turn == "none", "geçersiz dönüş")
	check(s.obstacles.is_empty(), "geçersiz engel atılır")
	LevelDB.errors.clear()


func _test_save_sanitize() -> void:
	section("Kayıt doğrulama")
	GameState.from_dict({
		"version": 1,
		"settings": {"sfx_volume": 7.0, "sensitivity": "yüksek", "vibration": "evet", "quality": 9, "music_volume": NAN},
		"levels": {"1": {"stars": 99, "best_time": -5, "perfect": "evet"}, "abc": {"stars": 3}, "2": "bozuk", "1000": {"stars": 3}},
		"outfit": "altin",
		"total_play_time": "çok",
	})
	check(near(float(GameState.settings.sfx_volume), 1.0), "ses 0..1 aralığına kırpılır")
	check(near(float(GameState.settings.sensitivity), 1.0), "yanlış tür varsayılana döner")
	check(GameState.settings.vibration == true, "bool olmayan titreşim varsayılan")
	check(int(GameState.settings.quality) == 2, "kalite 0..2")
	check(near(float(GameState.settings.music_volume), 0.5), "NaN müzik varsayılan")
	check(GameState.get_stars(1) == 3, "yıldız 0..3")
	check(float(GameState.get_level_record(1).best_time) == 0.0, "negatif süre 0")
	check(GameState.get_level_record(1).perfect == false, "bool olmayan perfect")
	check(not GameState.levels.has("abc") and not GameState.levels.has("2") and not GameState.levels.has("1000"), "bozuk bölüm kayıtları atılır")
	check(GameState.outfit == "klasik", "kilitli kıyafet seçili olamaz")
	check(GameState.total_play_time == 0.0, "bozuk oyun süresi")
	# İyileştirme mantığı
	GameState.from_dict({"version": 1})
	check(GameState.record_result(1, 1, 100.0, 50.0, false), "ilk sonuç rekordur")
	check(GameState.record_result(1, 2, 120.0, 70.0, false), "daha çok yıldız iyileştirmedir")
	check(GameState.get_stars(1) == 2 and near(float(GameState.get_level_record(1).best_time), 100.0), "en iyi süre korunur")
	check(not GameState.record_result(1, 1, 150.0, 10.0, false), "kötü sonuç rekor değil")
	check(GameState.is_unlocked_by_progress(2) and not GameState.is_unlocked_by_progress(3), "kilit kuralı (kilitler açıkken)")
	# Kilitler şimdilik kapalı: yeni kayıtla bile tüm bölümler oynanabilir
	GameState.from_dict({"version": 1})
	var all_open := true
	for lid in range(1, LevelDB.count() + 1):
		all_open = all_open and GameState.is_level_unlocked(lid)
	check(Config.LEVEL_LOCKS_ENABLED or all_open, "bölüm kilitleri kapalı: tüm bölümler açık")
	var ls := LevelSelect.new()
	add_child(ls)
	var locked_cards := 0
	for btn in ls.find_children("*", "Button", true, false):
		if (btn as Button).disabled:
			locked_cards += 1
	check(Config.LEVEL_LOCKS_ENABLED or locked_cards == 0, "bölüm seçiminde kilitli kart yok (%d)" % locked_cards)
	ls.queue_free()


func _test_save_files() -> void:
	section("Bozuk kayıt dosyası")
	var path := "user://test_corrupt.json"
	for content: String in ["", "{bozuk json", "[1,2,3]", "null", "\"metin\""]:
		var f := FileAccess.open(path, FileAccess.WRITE)
		f.store_string(content)
		f.close()
		check(GameState._read_json(path).is_empty(), "bozuk içerik güvenle reddedilir: '%s'" % content)
	DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	check(GameState._read_json("user://hic_yok.json").is_empty(), "olmayan dosya")


# ---------------------------------------------------------------- entegrasyon testleri

func _test_level_builds() -> void:
	section("Bölüm kurulumu")
	for L in LevelDB.all_levels():
		var holder := Node3D.new()
		add_child(holder)
		var info := LevelBuilder.new().build(L, holder)
		var g: AABB = info.goal_aabb
		var item := ItemDB.get_item(str(L.item))
		var foot := minf(item.size.x, item.size.z)
		check(g.size.x > foot and g.size.z > foot, "bölüm %d: hedef alan eşyadan büyük" % int(L.id))
		check(info.waypoints.size() >= 6, "bölüm %d: yol noktaları" % int(L.id))
		var want_y := 0.0 if L.building == "factory" else int(L.floors) * float(info.floor_height)
		check(absf(g.position.y - want_y) < 0.01, "bölüm %d: hedef doğru katta" % int(L.id))
		check(info.has("npc_pos") and info.has("npc_yaw"), "bölüm %d: ev sahibi konumu" % int(L.id))
		if str(L.goal) == "spot":
			var facing: Vector3 = info.goal_facing
			check(absf(facing.length() - 1.0) < 0.01 and absf(facing.y) < 0.01, "bölüm %d: yerleştirme yönü yatay" % int(L.id))
			var sb: Basis = info.spot_basis
			check((-sb.z).dot(facing) > 0.99, "bölüm %d: hayalet görüntü odaya bakıyor" % int(L.id))
		var npc_p: Vector3 = info.npc_pos
		check(not g.grow(0.2).has_point(npc_p + Vector3(0, 0.5, 0)), "bölüm %d: ev sahibi hedef alanın içinde değil" % int(L.id))
		await get_tree().physics_frame
		await get_tree().physics_frame
		# Yol noktalarının üstünde zemin olmalı (ışınla kontrol)
		var space := holder.get_world_3d().direct_space_state
		var ok := true
		for wp in info.waypoints:
			var q := PhysicsRayQueryParameters3D.create(wp + Vector3(0, 1.0, 0), wp + Vector3(0, -0.6, 0), Config.LAYER_WORLD)
			var hit := space.intersect_ray(q)
			if hit.is_empty() or absf(float(hit.position.y) - wp.y) > 0.45:
				ok = false
				printerr("    zemin yok: bölüm %d nokta %s" % [int(L.id), str(wp)])
		check(ok, "bölüm %d: tüm yol noktalarında zemin var" % int(L.id))
		# Yol noktası oyuncu boyunda boş olmalı (tavana/duvara gömülü değil)
		var clear := true
		for wp in info.waypoints:
			var qp := PhysicsShapeQueryParameters3D.new()
			var cap := CapsuleShape3D.new()
			cap.radius = 0.25
			cap.height = 1.6
			qp.shape = cap
			qp.transform = Transform3D(Basis(), wp + Vector3(0, 0.9, 0))
			qp.collision_mask = Config.LAYER_WORLD
			if not space.intersect_shape(qp, 1).is_empty():
				clear = false
				printerr("    dar nokta: bölüm %d nokta %s" % [int(L.id), str(wp)])
		check(clear, "bölüm %d: yol noktaları oyuncuya yetecek kadar boş" % int(L.id))
		holder.queue_free()
		await get_tree().process_frame


## Eşyayı oyuncunun eline verir (yanına ışınlayıp AL'a basar).
func _grab_item(game: Game) -> void:
	var p := game.player
	var to_item := game.item.global_position - p.global_position
	to_item.y = 0
	if to_item.length() < 0.01:
		to_item = Vector3.FORWARD
	p.teleport(game.item.global_position - to_item.normalized() * (1.0 + game.item.half.z) + Vector3(0, 0.05 - game.item.global_position.y, 0), atan2(-to_item.x, -to_item.z))
	for i in 5:
		await get_tree().physics_frame
	game.input.press("interact")
	for i in 30:
		await get_tree().physics_frame


## Koliyle merdiveni düz çıkmak hasar vermemeli (görünmeyen rampaya/korkuluğa çarpma yok).
func _test_stairs_no_phantom_damage() -> void:
	section("Merdivende görünmez çarpma yok")
	var game := Game.new()
	game.setup(1)
	add_child(game)
	for i in 30:
		await get_tree().physics_frame
	await _grab_item(game)
	var p := game.player
	var wps: Array = game.info.waypoints
	var start: Vector3 = wps[1] + Vector3(0, 0.05, -0.7)
	p.teleport(start, PI)
	p.carry.hold_basis = Basis()
	game.item.global_transform = p.carry.target_transform()
	game.item.grace = 0.5
	for i in 40:
		await get_tree().physics_frame
	var dur0 := game.item.durability
	var landing_y := float(game.info.floor_height) * 0.5
	for i in 300:
		# Ara sahanlığa varınca dur (arka duvara yürümesin)
		if p.global_position.y >= landing_y - 0.05:
			break
		game.input.move = Vector2(0, 0.7)
		await get_tree().physics_frame
	game.input.move = Vector2.ZERO
	for i in 20:
		await get_tree().physics_frame
	check(p.global_position.y > start.y + 0.8, "koliyle merdiven çıkılabiliyor (y=%.2f)" % p.global_position.y)
	check(game.item.durability >= dur0 - 1.0, "düz çıkışta hasar yok (%.1f -> %.1f)" % [dur0, game.item.durability])
	game.queue_free()
	await get_tree().process_frame


func _test_free_look() -> void:
	section("Serbest kamera")
	var game := Game.new()
	game.setup(1)
	add_child(game)
	for i in 30:
		await get_tree().physics_frame
	var start := game.player.global_position
	var cam_before := game.cam.focus_point()
	game.input.look_mode = true
	for i in 40:
		game.input.move = Vector2(0, 1)
		await get_tree().physics_frame
	game.input.move = Vector2.ZERO
	check(game.cam.free_look, "serbest bakış açılıyor")
	check(game.player.global_position.distance_to(start) < 0.2, "serbest bakışta karakter yerinde duruyor")
	check(game.cam.focus_point().distance_to(cam_before) > 1.0, "serbest bakışta kamera geziyor")
	game.cam.orbit(Vector2(0, -400))
	check(game.cam.pitch > 0.0, "kamera yukarı da bakabiliyor")
	game.input.look_mode = false
	for i in 5:
		await get_tree().physics_frame
	check(not game.cam.free_look, "serbest bakış kapanıyor")
	# SIDE: kamera yan açıda kalır, birkaç saniye sonra arkaya dönmez
	game.cam.preset("side")
	for i in 300:
		await get_tree().physics_frame
	var off := absf(wrapf(game.cam.yaw - game.player.get_yaw(), -PI, PI))
	check(absf(off - PI * 0.5) < 0.2, "SIDE açısı kendiliğinden geri dönmüyor (%.2f)" % off)
	game.cam.preset("back")
	for i in 120:
		await get_tree().physics_frame
	off = absf(wrapf(game.cam.yaw - game.player.get_yaw(), -PI, PI))
	check(off < 0.2, "BACK ile kamera arkaya dönüyor")
	game.queue_free()
	await get_tree().process_frame


## Giriş kapısı: her apartman bölümünde eşyayla sokaktan hole dümdüz girilir (kapı kanatları
## cepheye yaslı, önünü daraltmaz), eşya hasar almaz.
func _test_entrance_pass() -> void:
	section("Giriş kapısından geçiş")
	for id in range(1, 16):
		var game := Game.new()
		game.setup(id)
		add_child(game)
		for i in 10:
			await get_tree().physics_frame
		await _grab_item(game)
		var p := game.player
		var it := game.item
		var hb := Basis(Vector3.UP, PI * 0.5) if it.half.x > it.half.z + 0.01 else Basis()
		if it.half.y * 2.0 > 1.2 and not it.is_back_carry():
			hb = Basis(Vector3.RIGHT, -PI * 0.5)
		p.carry.hold_basis = hb
		# Kapının tam önünden, eşya sokakta kalacak kadar geriden başla
		var back := 1.6 + (0.0 if it.is_back_carry() else maxf(it.half.x, maxf(it.half.y, it.half.z)) * 2.0)
		p.teleport(Vector3(0, 0.05, -back), PI)
		it.global_transform = p.carry.target_transform()
		it.grace = 1.0
		for i in 5:
			await get_tree().physics_frame
		var dur0: float = it.durability
		var inside := func() -> bool:
			# Önde taşınan eşya kapıdan tamamen geçti mi / sırttaki eşyayla oyuncu holde mi
			if it.is_back_carry():
				return p.global_position.z > 0.5
			# Eşyanın ortası kapı çizgisini geçti (uzun eşya holde merdiven şeridine döner)
			return it.global_position.z > 0.15
		for frame in 900:
			p.stamina = Config.STAMINA_MAX
			game.input.move = Vector2(0, 0.8)
			await get_tree().physics_frame
			if inside.call():
				break
		game.input.move = Vector2.ZERO
		check(inside.call() and p.is_holding(), "bölüm %d (%s): eşya kapıdan hole girdi (z=%.2f)" % [id, it.data.name, it.global_position.z])
		check(it.durability > dur0 - 1.0, "bölüm %d: kapıdan geçerken hasar yok (%.1f)" % [id, it.durability])
		game.queue_free()
		await get_tree().process_frame


## Merdiven başı: oyuncu henüz düz zemindeyken eşyanın alt kenarı basamaklara takılmamalı
## (eşya önceden yükselir). Her apartman bölümünde kendi eşyasıyla ara sahanlığa kadar çıkılır.
func _test_stair_entry() -> void:
	section("Merdiven başı (eşya basamağa takılmaz)")
	for id in range(1, 16):
		var game := Game.new()
		game.setup(id)
		add_child(game)
		for i in 10:
			await get_tree().physics_frame
		await _grab_item(game)
		var p := game.player
		var it := game.item
		# Oyuncunun yapacağı gibi: uzun kenar ileri; uzun boylu eşya (gardırop) alçak merdiven
		# tavanı için yatırılır. Sırttaki eşya dik kalır.
		var hb := Basis(Vector3.UP, PI * 0.5) if it.half.x > it.half.z + 0.01 else Basis()
		if it.half.y * 2.0 > 1.2 and not it.is_back_carry():
			hb = Basis(Vector3.RIGHT, -PI * 0.5)
		p.carry.hold_basis = hb
		var wps: Array = game.info.waypoints.duplicate()
		# Holün içinde, merdiven şeridinin hizasından başla (uzun eşya çapraz girmesin)
		# Sırttaki eşya arkada durur: holün içinde kalması için başlangıç biraz daha içeride
		wps[0] = Vector3(wps[1].x, 0.0, wps[1].z - 0.5 if it.is_back_carry() else minf(wps[1].z - 1.2, 0.6))
		p.teleport(Vector3(wps[0]) + Vector3(0, 0.05, 0), PI)   # +Z: merdivene bakar
		it.global_transform = p.carry.target_transform()
		it.grace = 1.0
		for i in 5:
			await get_tree().physics_frame
		var idx := 1
		for frame in 1500:
			p.stamina = Config.STAMINA_MAX
			var d: Vector3 = Vector3(wps[idx]) - p.global_position
			d.y = 0.0
			if d.length() < 0.6:
				idx += 1
				if idx > 2:
					break
				continue
			if p.global_position.y > float(wps[2].y) - 0.3:
				break
			var diff := wrapf(atan2(-d.x, -d.z) - p.get_yaw(), -PI, PI)
			game.input.move = Vector2(clampf(-diff * 3.0, -1.0, 1.0), 0.8 if absf(diff) < 0.3 else 0.0)
			await get_tree().physics_frame
		game.input.move = Vector2.ZERO
		check(p.global_position.y > float(wps[2].y) - 0.3, "bölüm %d (%s): merdivenden ara sahanlığa çıkıldı (y=%.2f)" % [id, it.data.name, p.global_position.y])
		check(p.is_holding(), "bölüm %d: eşya elde" % id)
		game.queue_free()
		await get_tree().process_frame


## Fabrika labirenti: sıralar yolu gerçekten kapatır ama dev eşya her açıklıktan geçebilir.
func _test_factory_maze() -> void:
	section("Fabrika labirenti")
	for fid in range(16, 21):
		var L := LevelDB.get_level(fid)
		var holder := Node3D.new()
		add_child(holder)
		var info := LevelBuilder.new().build(L, holder)
		var f: Dictionary = info.factory
		var bars: Array = f.barriers
		var sz: Vector3 = ItemDB.get_item(str(L.item)).size
		var maxfoot := maxf(sz.x, sz.z)
		check(bars.size() >= 2, "bölüm %d: en az iki labirent sırası (%d)" % [fid, bars.size()])
		var W: float = f.width
		var sides := {}
		var last_z := -100.0
		for bd: Dictionary in bars:
			var cover := float(bd.x1) - float(bd.x0)
			check(cover >= W * 0.38, "bölüm %d: sıra salonun büyük kısmını kapatıyor (%.1f/%.1f)" % [fid, cover, W])
			check(W - cover >= maxfoot + 3.0, "bölüm %d: açıklık eşyaya yetiyor (%.1f)" % [fid, W - cover])
			check(absf(float(bd.z) - float(f.gate_z)) > float(f.gate_clear), "bölüm %d: kapının önü/arkası boş" % fid)
			check(float(bd.z) - last_z > maxfoot + 4.0, "bölüm %d: sıralar arası dönmeye yetiyor" % fid)
			last_z = float(bd.z)
			sides[float(bd.side)] = true
		check(sides.size() == 2, "bölüm %d: açıklıklar sağlı sollu (zikzak)" % fid)
		check(float(bars[-1].z) + 6.0 < float(info.goal_center.z) - sz.z * 0.5, "bölüm %d: hedef labirentin dışında" % fid)
		holder.queue_free()
		await get_tree().process_frame


## Otomatik pilot: dev eşyayla yol noktalarını izleyerek labirenti, kapıyı geçip hedefe ulaşır.
## Kapıya sığmayan eşya kapı bölgesinde yatırılır/çevrilir, geçince tekrar dikilir.
func _test_factory_autopilot(fid: int) -> void:
	section("Fabrika otomatik pilot: bölüm %d" % fid)
	var game := Game.new()
	game.setup(fid)
	add_child(game)
	for i in 20:
		await get_tree().physics_frame
	await _grab_item(game)
	check(game.player.is_holding(), "dev eşya elde")
	for i in 10:
		await get_tree().physics_frame
	check(game.item.get_proximity_faces().is_empty(), "bölüm %d: açık alanda yanlış çarpma uyarısı yok %s" % [fid, str(game.item.get_proximity_faces())])
	var f: Dictionary = game.info.factory
	var gz: float = f.gate_z
	var gate: Vector2 = f.gate
	var half: Vector3 = game.item.half
	var pass_basis := Basis()
	if half.x * 2.0 > gate.x - 0.4 or half.y * 2.0 > gate.y - 0.4:
		if half.z * 2.0 < gate.x - 0.4 and half.y * 2.0 < gate.y - 0.4:
			pass_basis = Basis(Vector3.UP, PI * 0.5)
		else:
			pass_basis = Basis(Vector3.RIGHT, -PI * 0.5)
	var wps: Array = game.info.waypoints
	var idx := 1
	var p := game.player
	var stuck := 0
	var hits := []
	game.item.damaged.connect(func(amount: float, _dur: float, face: String, _hard: bool) -> void:
		if amount >= 2.0:
			hits.append("%.0f@%s(%.0f,%.0f)" % [amount, face, game.item.global_position.x, game.item.global_position.z]))
	var last := p.global_position
	var phase := 0
	for frame in 12000:
		if game.phase != Game.Phase.PLAYING:
			break
		p.stamina = Config.STAMINA_MAX   # pilot dinlenmez; yorgunluk ayrı test edildi
		var pos := p.global_position
		# Kapı bölgesi: yatır / çevir, geçince dik. Oyuncu gibi yavaş yavaş (oyunun dönüş sınırıyla)
		if phase == 0 and pos.z > gz - float(f.gate_clear) + 3.0 and pass_basis != Basis():
			phase = 1
		elif phase == 1 and pos.z > gz + 2.0:
			phase = 2
		var want_b := pass_basis if phase == 1 else Basis()
		var hb: Basis = p.carry.hold_basis
		var qa := hb.get_rotation_quaternion()
		var qb := want_b.get_rotation_quaternion()
		var ang := qa.angle_to(qb)
		if ang > 0.001:
			var step := deg_to_rad(p.carry.max_rotation_deg(1.0 / 60.0))
			p.carry.hold_basis = Basis(qa.slerp(qb, minf(1.0, step / ang)))
			if ang > deg_to_rad(3.0):
				# Çevirirken dur (oyuncu da önce çevirir, sonra yürür)
				game.input.move = Vector2.ZERO
				await get_tree().physics_frame
				continue
		var tgt: Vector3 = wps[idx]
		var d := tgt - pos
		d.y = 0.0
		if d.length() < 1.8 and idx < wps.size() - 1:
			idx += 1
			continue
		var want := atan2(-d.x, -d.z)
		var diff := wrapf(want - p.get_yaw(), -PI, PI)
		var mv := Vector2(clampf(-diff * 3.0, -1.0, 1.0), 1.0 if absf(diff) < 0.3 else 0.0)
		if idx == wps.size() - 1 and d.length() < 2.0:
			mv = Vector2.ZERO
			game.input.move = mv
			break
		game.input.move = mv
		await get_tree().physics_frame
		if frame % 300 == 299:
			if pos.distance_to(last) < 0.5:
				stuck += 1
				printerr("    pilot takıldı: bölüm %d nokta %d konum %s" % [fid, idx, str(pos)])
				if stuck > 3:
					break
			last = pos
	game.input.move = Vector2.ZERO
	check(idx == wps.size() - 1, "bölüm %d: labirent ve kapı geçildi (yol noktası %d/%d)" % [fid, idx, wps.size() - 1])
	check(p.is_holding(), "bölüm %d: eşya hâlâ elde" % fid)
	if game.item.durability <= 60.0:
		printerr("    büyük darbeler: ", hits)
	check(game.item.durability > 60.0, "bölüm %d: eşya sağlam (%.0f)" % [fid, game.item.durability])
	game.queue_free()
	await get_tree().process_frame


## Fabrika: dik duran dev cıvata kapıdan geçmez; yatırılınca geçer, hasar almaz.
func _test_factory_gate() -> void:
	section("Fabrika: dev eşya kapıdan")
	var game := Game.new()
	game.setup(17)
	add_child(game)
	for i in 20:
		await get_tree().physics_frame
	await _grab_item(game)
	check(game.player.is_holding(), "dev cıvata kaldırılıyor")
	var f: Dictionary = game.info.factory
	var gz: float = float(f.gate_z)
	var gate: Vector2 = f.gate
	var ext := DamageModel.rotated_half_extents(game.player.carry.hold_basis, game.item.half)
	check(ext.y * 2.0 > gate.y, "dik dururken kapıdan yüksek (%.1f > %.1f)" % [ext.y * 2.0, gate.y])
	# Yatır: ileri doğru 90° (eşya boylu boyunca önde uzanır)
	game.player.carry.hold_basis = Basis(Vector3.RIGHT, -PI * 0.5)
	ext = DamageModel.rotated_half_extents(game.player.carry.hold_basis, game.item.half)
	check(ext.y * 2.0 + 0.1 < gate.y and ext.x * 2.0 < gate.x, "yatınca kapıya sığıyor")
	var start := Vector3(0, 0.05, gz - ext.z * 2.0 - 3.0)
	game.player.teleport(start, PI)
	game.item.global_transform = game.player.carry.target_transform()
	game.item.grace = 1.0
	for i in 10:
		await get_tree().physics_frame
	var dur0: float = game.item.durability
	for i in 900:
		game.input.move = Vector2(0, 1)
		await get_tree().physics_frame
		if game.player.global_position.z > gz + 2.0:
			break
	game.input.move = Vector2.ZERO
	check(game.player.global_position.z > gz + 2.0, "taşıyıcı kapıdan geçti (z=%.1f)" % game.player.global_position.z)
	check(game.player.is_holding(), "eşya hâlâ elde")
	check(game.item.durability > dur0 - 3.0, "kapıdan geçerken hasar yok (%.1f)" % game.item.durability)
	game.queue_free()
	await get_tree().process_frame


## Kedi: hafif değmede yalnızca kaçar; hızla çarpılınca ya da üstüne bastırılınca ezilir
## (ses, yassılaşma, yıldızlar, bağırış), sonra eski haline döner ve kaçar.
func _test_cat_squash() -> void:
	section("Kedi ezilmesi")
	var holder := Node3D.new()
	add_child(holder)
	var cat := Cat.new()
	cat.setup([Vector3(0, 0, 0), Vector3(2, 0, 0)])
	holder.add_child(cat)
	var got := [0]
	cat.squashed.connect(func() -> void: got[0] += 1)
	await get_tree().physics_frame
	cat.on_bumped(0.3, false)
	check(cat.squash_count == 0 and not cat.is_squashed(), "yavaş değme ezmez (kedi kaçar)")
	cat.on_bumped(1.4, false)
	check(cat.squash_count == 1 and got[0] == 1 and cat.is_squashed(), "hızla çarpınca kedi ezilir")
	for i in 12:
		await get_tree().physics_frame
	var vis := cat.get_child(1) as Node3D
	for c in cat.get_children():
		if c is Node3D and not (c is CollisionShape3D) and c.get_child_count() > 3:
			vis = c
			break
	check(vis.scale.y < 0.5 and vis.scale.x > 1.2, "kedi yassılaşır (%.2f)" % vis.scale.y)
	var labels := 0
	var fur := 0
	for c in holder.get_children():
		if c is Label3D:
			labels += 1
		elif c is MeshInstance3D:
			fur += 1
	check(labels == 1, "bağırış yazısı çıkar")
	check(fur >= 10, "tüyler saçılır (%d)" % fur)
	var stars := 0
	for c in cat.get_children():
		if c is Node3D and c.get_child_count() == 4 and c.get_child(0) is MeshInstance3D and (c.get_child(0) as MeshInstance3D).mesh is PrismMesh:
			stars += 1
	check(stars == 1, "başında yıldızlar döner")
	cat.on_bumped(2.0, false)
	check(cat.squash_count == 1, "art arda ezilmez (bekleme süresi)")
	for i in 70:
		await get_tree().physics_frame
	check(not cat.is_squashed() and absf(vis.scale.y - 1.0) < 0.05, "kedi eski haline döner")
	for i in 130:
		await get_tree().physics_frame
	cat.on_bumped(0.3, true)
	check(cat.squash_count == 2, "üstüne bastırılınca (eşya) ezilir")
	holder.queue_free()
	await get_tree().process_frame
	# Oyun içinde: koli kaldırımdaki kedinin üstüne düşer
	var game := Game.new()
	game.setup(1)
	add_child(game)
	var gcat := Cat.new()
	gcat.setup([Vector3(3.0, 0.0, -2.6), Vector3(5.0, 0.0, -2.6)])
	game.add_child(gcat)
	for i in 10:
		await get_tree().physics_frame
	gcat._pause = 100.0                        # kedi yerinde dursun
	game.item.global_transform = Transform3D(Basis(), gcat.global_position + Vector3(0, 1.3, 0))
	game.item.drop(Vector3.ZERO)
	for i in 90:
		await get_tree().physics_frame
		if gcat.squash_count > 0:
			break
	check(gcat.squash_count >= 1, "eşya üstüne düşünce kedi ezilir")
	game.queue_free()
	await get_tree().process_frame


## Ev sahipleri kadın: Blender modeli yüklenir, her kişi kendi parçalarıyla kurulur,
## bölümler farklı kadınlar gösterir, fabrikada baretli ustabaşı.
func _test_women() -> void:
	section("Ev sahibi kadınlar")
	check(WomanVisual.available(), "Blender modeli (models/women.glb) yükleniyor")
	var need := ["head", "nose", "lips", "ears", "neck", "hand", "forearm", "upper_arm", "foot", "skirt",
		"skirt_long", "hair_long", "hair_bob", "hair_curly", "scarf", "glasses", "hardhat", "vest"]
	for k in ["slim", "avg", "curvy", "plump"]:
		need.append_array(["torso_" + k, "pelvis_" + k, "thigh_" + k, "shin_" + k, "apron_bib_" + k])
	var missing := []
	for nm in need:
		if not WomanVisual.meshes().has(nm):
			missing.append(nm)
	check(missing.is_empty(), "tüm parçalar var %s" % str(missing))
	var all: Array = WomanVisual.PRESETS.duplicate()
	all.append(WomanVisual.FOREMAN)
	var styles := {}
	var bodies := {}
	var skins := {}
	for p: Dictionary in all:
		var w := WomanVisual.new(p)
		add_child(w)
		var parts := 0
		for c in w.find_children("*", "MeshInstance3D", true, false):
			parts += 1
		check(parts >= 30 and w.find_child("head", true, false) != null, "%s: model kuruldu (%d parça)" % [p.name, parts])
		for i in 5:
			w.update_anim(1.0 / 60.0, {"speed": 0.0, "wave": i > 2})
		styles[p.hair] = true
		bodies[p.body] = true
		skins[p.skin] = true
		w.queue_free()
	check(styles.size() >= 6 and bodies.size() == 4 and skins.size() >= 8, "çeşitli: %d saç modeli, %d vücut tipi, %d ten rengi" % [styles.size(), bodies.size(), skins.size()])
	await get_tree().process_frame
	# Oyunda: ev sahibi kadın, bölümler farklı kişiler; fabrikada ustabaşı
	var seen := {}
	for lid in [1, 2, 3, 16]:
		var game := Game.new()
		game.setup(lid)
		add_child(game)
		await get_tree().process_frame
		var v = game.npc._visual
		check(v is WomanVisual, "bölüm %d: ev sahibi kadın" % lid)
		if v is WomanVisual:
			seen[(v as WomanVisual).preset.name] = true
			if lid == 16:
				check((v as WomanVisual).find_child("hardhat", true, false) != null, "fabrikada baretli ustabaşı")
		game.queue_free()
		await get_tree().process_frame
	check(seen.size() == 4, "bölümlerde farklı kadınlar (%d)" % seen.size())


## Yürüyüş gerçekçiliği: kalça çift destekte en alçak, kollar bacaklara zıt, salınan dizi bükük,
## önde ağır yükte gövde geriye, sırtta yükte öne; yükle adım kısalır; dururken nefes alır.
func _test_gait() -> void:
	section("Yürüyüş animasyonu")
	var v := PlayerVisual.new()
	add_child(v)
	await get_tree().process_frame
	var walk := {"speed": 1.5, "holding": false}
	for i in 60:
		v.update_anim(1.0 / 60.0, walk)
	# Fazı elle kur ve ölç
	var probe := func(ph: float, st: Dictionary) -> void:
		v._phase = ph
		v.update_anim(0.0001, st)
	probe.call(0.0, walk)            # orta duruş (sol bacak salınımda, dikey)
	var y_mid: float = v._hips.position.y
	var knee_swing: float = -v._knee_l.rotation.x
	var knee_stance: float = -v._knee_r.rotation.x
	probe.call(PI * 0.5, walk)       # çift destek (sol önde, sağ arkada)
	var y_double: float = v._hips.position.y
	var thigh_l: float = v._hip_l.rotation.x
	var arm_l: float = v._sh_l.rotation.x
	var arm_r: float = v._sh_r.rotation.x
	check(y_double < y_mid - 0.01, "kalça adımlar arasında (çift destek) en alçakta")
	check(knee_swing > knee_stance + 0.4, "salınan bacağın dizi bükülür")
	check(thigh_l > 0.2 and arm_l < 0.0 and arm_r > 0.0, "kollar bacaklara zıt sallanır")
	# Önde ağır yük: geriye yaslan; sırtta: öne eğil
	for i in 120:
		v.update_anim(1.0 / 60.0, {"speed": 0.8, "holding": true, "weight": 62.0})
	check(v._lean > 0.05, "önde ağır yükte gövde dengeyi korumak için geriye yaslanır (%.2f)" % v._lean)
	for i in 120:
		v.update_anim(1.0 / 60.0, {"speed": 0.8, "holding": true, "back": true, "weight": 58.0})
	check(v._lean < -0.25, "sırtta yükte öne eğilir (%.2f)" % v._lean)
	# Yükle adım kısalır: aynı hızda faz daha hızlı ilerler (daha sık, kısa adım)
	# (faz −π..π aralığında sarılır: sarılmayacak kadar kısa ölç)
	v._phase = -3.0
	for i in 10:
		v.update_anim(1.0 / 60.0, {"speed": 1.0, "holding": false})
	var free_ph: float = v._phase + 3.0
	v._phase = -3.0
	for i in 10:
		v.update_anim(1.0 / 60.0, {"speed": 1.0, "holding": true, "weight": 62.0})
	check(v._phase + 3.0 > free_ph * 1.15, "ağır yükte adımlar kısalır (daha sık)")
	# Dururken nefes: gövde hafifçe hareket eder
	var rx := []
	for i in 180:
		v.update_anim(1.0 / 60.0, {"speed": 0.0, "holding": false})
		rx.append(v._torso.rotation.x)
	check(rx.max() - rx.min() > 0.01, "dururken nefes alır")
	# Yerinde dönerken küçük adımlar
	var knees := []
	for i in 90:
		v.update_anim(1.0 / 60.0, {"speed": 0.0, "turn": 1.0, "holding": false})
		knees.append(-v._knee_l.rotation.x)
	check(knees.max() - knees.min() > 0.15, "yerinde dönerken adım atar")
	v.queue_free()
	await get_tree().process_frame


## Kaldıraç: eşya ucundan (gövdeden uzakta) tutulunca dayanıklılık daha hızlı biter, çubuk uyarır.
func _test_leverage() -> void:
	section("Kaldıraç (ucundan tutma)")
	check(DamageModel.stamina_rate(true, 19.0, true, false, 2.0) < DamageModel.stamina_rate(true, 19.0, true, false, 1.0) * 1.8, "çarpan tüketimi artırır")
	check(is_equal_approx(DamageModel.stamina_rate(true, 19.0, true, false), DamageModel.stamina_rate(true, 19.0, true, false, 1.0)), "varsayılan çarpan 1 (eski davranış)")
	var game := Game.new()
	game.setup(4)   # büyük TV
	add_child(game)
	for i in 10:
		await get_tree().physics_frame
	await _grab_item(game)
	var p := game.player
	check(p.is_holding(), "büyük TV elde")
	var used := []
	var factors := []
	var straining := []
	for hb: Basis in [Basis(), Basis(Vector3.UP, PI * 0.5)]:
		p.carry.hold_basis = hb       # önce enine (gövdeye yakın), sonra uzunlamasına (ucundan)
		game.item.global_transform = p.carry.target_transform()
		for i in 5:
			await get_tree().physics_frame
		p.stamina = 100.0
		for i in 120:
			await get_tree().physics_frame
		used.append(100.0 - p.stamina)
		factors.append(p.carry.leverage())
		straining.append(game.hud.is_stamina_straining())
	check(float(factors[0]) < 1.1, "enine, gövdeye yakın: çarpan ~1 (%.2f)" % factors[0])
	check(float(factors[1]) > 1.6, "ucundan tutunca çarpan büyük (%.2f)" % factors[1])
	check(float(used[1]) > float(used[0]) * 1.5, "ucundan tutunca dayanıklılık daha hızlı biter (%.1f > %.1f)" % [used[1], used[0]])
	check(not straining[0] and straining[1], "dayanıklılık çubuğu yalnızca zorlanınca uyarır")
	# Kollar yukarı (LIFT) çarpanı artırır
	var before: float = p.carry.leverage()
	p.carry.lift = 0.4
	check(p.carry.leverage() > before + 0.1, "kollar kalkınca zorlanma artar")
	p.carry.lift = 0.0
	game.queue_free()
	await get_tree().process_frame
	# Gövdeye yakın koli: etkilenmez. Sırttaki buzdolabı ve dev eşya: kural dışı.
	for spec: Array in [[1, "koli"], [15, "sırttaki buzdolabı"], [16, "dev ördek"]]:
		var g2 := Game.new()
		g2.setup(int(spec[0]))
		add_child(g2)
		for i in 10:
			await get_tree().physics_frame
		await _grab_item(g2)
		check(g2.player.is_holding() and g2.player.carry.leverage() < 1.1, "%s: çarpan ~1 (%.2f)" % [spec[1], g2.player.carry.leverage()])
		g2.queue_free()
		await get_tree().process_frame


func _basis_angle_deg(a: Basis, b: Basis) -> float:
	return rad_to_deg(a.get_rotation_quaternion().angle_to(b.get_rotation_quaternion()))


func _tap_pad(game: Game, id: String) -> void:
	_rot_before = game.player.carry.rotated_total_deg
	var b: TouchButton = game.touch.buttons[id]
	b.touch_down(0)
	for i in 3:
		await get_tree().physics_frame
	b.touch_up()
	# Dokunuş bir sonraki karede adıma dönüşür: adım başlayana kadar bekle
	for i in 10:
		await get_tree().physics_frame
		if game.player.carry.is_stepping() or game.player.carry.rotated_total_deg != _rot_before:
			break


var _rot_before := 0.0


func _wait_step(game: Game, max_frames: int = 120) -> void:
	for i in max_frames:
		await get_tree().physics_frame
		if not game.player.carry.is_stepping():
			break
	for i in 2:
		await get_tree().physics_frame


## Yön tuşu takımı: dokun = temiz 90° adım (yumuşak), basılı tut = akıcı dönüş, hizalama yardımı.
func _test_rotation_pad() -> void:
	section("Yön tuşları (eşyayı çevirme)")
	var game := Game.new()
	game.setup(1)
	add_child(game)
	for i in 20:
		await get_tree().physics_frame
	var t := game.touch
	for id: String in TouchControls.ROT_KEYS:
		check(not t.buttons[id].visible, "%s eşya yokken gizli" % id)
	game.input.step_rotation(0, 1.0)    # eşya yokken basılan adım (Z/X) birikmemeli
	for i in 3:
		await get_tree().physics_frame
	await _grab_item(game)
	var p := game.player
	var c := p.carry
	check(p.is_holding(), "koli elde")
	check(not c.is_stepping() and game.input.rot_steps == Vector3.ZERO, "eşya yokken basılan adım sonradan uygulanmaz")
	for id: String in TouchControls.ROT_KEYS:
		check(t.buttons[id].visible and t.buttons[id].enabled, "%s eşya elde iken görünür ve açık" % id)
	check(t.buttons.reset.visible and t.buttons.reset.icon == "gizmo", "ortada duruş göstergesi (DÜZELT)")
	# Yerleşim: sol ok solda, üst ok üstte; sol el düzeninde de anlamları korunur
	for lh: bool in [false, true]:
		GameState.set_setting("left_handed", lh)
		for i in 3:
			await get_tree().process_frame
		t._layout()
		var bl: Vector2 = t.buttons.rot_turn_l.position
		var br: Vector2 = t.buttons.rot_turn_r.position
		var bf: Vector2 = t.buttons.rot_tilt_f.position
		var bb: Vector2 = t.buttons.rot_tilt_b.position
		var pc: Vector2 = t.buttons.reset.position + t.buttons.reset.size * 0.5
		check(bl.x < br.x and bf.y < bb.y, "oklar doğru yerde (sol el: %s)" % lh)
		check((pc.x > t.size.x * 0.5) != lh, "takım başparmak tarafında (sol el: %s)" % lh)
		var overlap := false
		var ids: Array = t.buttons.keys()
		for i in ids.size():
			for j in range(i + 1, ids.size()):
				var a: TouchButton = t.buttons[ids[i]]
				var b: TouchButton = t.buttons[ids[j]]
				var ca := a.position + a.size * 0.5
				var cb := b.position + b.size * 0.5
				if ca.distance_to(cb) < a.radius + b.radius + 2.0:
					overlap = true
					printerr("    üst üste: %s / %s" % [ids[i], ids[j]])
		check(not overlap, "düğmeler üst üste binmiyor (sol el: %s)" % lh)
	GameState.set_setting("left_handed", false)
	t._layout()
	# Dokun: sağa 90°, yumuşak (anında değil)
	c.hold_basis = Basis()
	await _tap_pad(game, "rot_turn_r")
	var mid := _basis_angle_deg(c.hold_basis, Basis())
	check(mid > 3.0 and mid < 87.0, "adım yumuşak ilerliyor (%.1f°)" % mid)
	await _wait_step(game)
	check(_basis_angle_deg(c.hold_basis, Basis(Vector3.UP, -PI * 0.5)) < 0.5, "dokunuş = sağa tam 90° (%.2f°)" % _basis_angle_deg(c.hold_basis, Basis(Vector3.UP, -PI * 0.5)))
	check(c.hold_basis.z.dot(Vector3.LEFT) > 0.99, "önü sağa döndü")
	# Eğik tutulan eşya: dokunuş bir sonraki temiz duruşa oturur
	c.hold_basis = Basis(Vector3.UP, deg_to_rad(-30.0)) * Basis(Vector3.RIGHT, deg_to_rad(8.0))
	await _tap_pad(game, "rot_turn_r")
	await _wait_step(game)
	check(_basis_angle_deg(c.hold_basis, Basis(Vector3.UP, -PI * 0.5)) < 0.5, "eğikten sonra temiz 90° duruş")
	# Art arda iki dokunuş = 180°
	c.hold_basis = Basis()
	await _tap_pad(game, "rot_turn_l")
	await _tap_pad(game, "rot_turn_l")
	await _wait_step(game, 200)
	check(_basis_angle_deg(c.hold_basis, Basis(Vector3.UP, PI)) < 0.5, "iki dokunuş = 180° (%.1f°)" % _basis_angle_deg(c.hold_basis, Basis(Vector3.UP, PI)))
	# Öne yatır: üst yüz ileri (oyuncudan uzağa); ters dikey ayarı okları etkilemez
	GameState.set_setting("invert_pitch", true)
	c.hold_basis = Basis()
	await _tap_pad(game, "rot_tilt_f")
	await _wait_step(game)
	check(c.hold_basis.y.dot(Vector3.FORWARD) > 0.99, "öne yatır: üst yüz ileri bakıyor")
	GameState.set_setting("invert_pitch", false)
	# Sağa devir: üst yüz sağa
	c.hold_basis = Basis()
	await _tap_pad(game, "rot_roll_r")
	await _wait_step(game)
	check(c.hold_basis.y.dot(Vector3.RIGHT) > 0.99, "sağa devir: üst yüz sağa bakıyor")
	# Basılı tut: akıcı, sürekli dönüş; bırakınca ek 90° adım yok
	c.hold_basis = Basis()
	var bt: TouchButton = t.buttons.rot_turn_r
	bt.touch_down(0)
	var seen := []
	for i in 45:
		await get_tree().physics_frame
		if i % 15 == 14:
			seen.append(_basis_angle_deg(c.hold_basis, Basis()))
	bt.touch_up()
	for i in 3:
		await get_tree().physics_frame
	var held := _basis_angle_deg(c.hold_basis, Basis())
	check(float(seen[0]) < float(seen[1]) and float(seen[1]) < float(seen[2]), "basılı tutunca sürekli döner (%s)" % str(seen))
	check(held > 15.0 and held < 75.0, "basılı tutma serbest açı verir, adım atmaz (%.1f°)" % held)
	check(not c.is_stepping(), "uzun basış sonrası adım sırası boş")
	# Hizalama yardımı: 90°'ye birkaç derece yakın bırakılınca oturur; uzaksa dokunmaz
	c.hold_basis = Basis(Vector3.UP, deg_to_rad(4.0))
	c._since_free_rot = 0.0
	for i in 40:
		await get_tree().physics_frame
	check(_basis_angle_deg(c.hold_basis, Basis()) < 0.3, "4° sapma kendiliğinden hizalandı")
	c.hold_basis = Basis(Vector3.UP, deg_to_rad(20.0))
	c._since_free_rot = 0.0
	for i in 40:
		await get_tree().physics_frame
	check(absf(_basis_angle_deg(c.hold_basis, Basis()) - 20.0) < 0.5, "20° bilerek verilen açı korunur")
	# Duruş göstergesi eşyayı izler
	await get_tree().physics_frame
	check(t.buttons.reset.gizmo_basis.is_equal_approx(c.hold_basis), "gösterge eşyanın duruşunu gösterir")
	# DÜZELT: göstergeye dokununca düz duruş
	t.buttons.reset.touch_down(1)
	t.buttons.reset.touch_up()
	for i in 3:
		await get_tree().physics_frame
	check(_basis_angle_deg(c.hold_basis, Basis()) < 0.1, "göstergeye dokunmak duruşu düzeltir")
	# Bırakınca takım gizlenir, basılı kalan tuş adım üretmez
	t.buttons.rot_turn_r.touch_down(0)
	game.input.press("interact")
	for i in 20:
		await get_tree().physics_frame
	t.buttons.rot_turn_r.touch_up()
	for i in 3:
		await get_tree().physics_frame
	check(not p.is_holding() and not t.buttons.rot_turn_r.visible, "bırakınca yön tuşları gizlenir")
	check(game.input.rot_steps == Vector3.ZERO and game.input.pad_rotate == Vector3.ZERO, "bırakınca bekleyen dönüş kalmaz")
	game.queue_free()
	await get_tree().process_frame
	# Dev eşya: adım da uç hızı sınırına uyar
	var g2 := Game.new()
	g2.setup(16)
	add_child(g2)
	for i in 10:
		await get_tree().physics_frame
	await _grab_item(g2)
	var c2 := g2.player.carry
	check(g2.player.is_holding() and c2.is_giant(), "dev eşya elde")
	var lim := c2.max_rotation_deg(1.0 / 60.0)
	await _tap_pad(g2, "rot_turn_r")
	var prev := c2.hold_basis
	var worst := 0.0
	for i in 60:
		await get_tree().physics_frame
		worst = maxf(worst, _basis_angle_deg(c2.hold_basis, prev))
		prev = c2.hold_basis
	check(worst <= lim + 0.05 and worst > 0.0, "dev eşya yavaş döner (kare başı %.2f° ≤ %.2f°)" % [worst, lim])
	g2.queue_free()
	await get_tree().process_frame


## Birinci şahıs: kamera gözde, kafa dönerken gövde/eller/eşya sabit; LOOK ile üçüncü şahsa dönülür.
func _test_first_person() -> void:
	section("Birinci şahıs")
	var game := Game.new()
	game.setup(1)
	add_child(game)
	for i in 20:
		await get_tree().physics_frame
	await _grab_item(game)
	check(game.player.is_holding(), "koli elde")
	game.input.press("cam_first")
	for i in 5:
		await get_tree().physics_frame
	check(game.cam.first_person, "1P ile birinci şahıs açılıyor")
	check(game.touch.buttons.fpv.toggled, "1P butonu açık görünüyor")
	var eye := game.player.visual.eye_position()
	check(game.cam.camera.global_position.distance_to(eye) < 0.05, "kamera gözde")
	check(not game.player.visual._head.visible, "birinci şahısta kafa görüşü kapatmıyor")
	var body_yaw := game.player.get_yaw()
	var item_xf := game.item.global_transform
	game.cam.orbit(Vector2(-260, 0))
	for i in 10:
		await get_tree().physics_frame
	check(game.cam.fp_yaw > 0.5, "kafa yana dönüyor")
	check(absf(game.player.get_yaw() - body_yaw) < 0.001, "kafa dönerken gövde dönmüyor")
	check(game.item.global_transform.origin.distance_to(item_xf.origin) < 0.02, "kafa dönerken eşya yerinde")
	var fwd := -game.cam.camera.global_basis.z
	var body_fwd := Vector3(-sin(body_yaw), 0, -cos(body_yaw))
	check(fwd.dot(body_fwd) < 0.85, "bakış gövdeden farklı yöne")
	game.cam.orbit(Vector2(0, -2000))
	check(absf(game.cam.fp_pitch - deg_to_rad(Config.FP_PITCH_UP_DEG)) < 0.01, "yukarı bakış sınırlı")
	game.cam.orbit(Vector2(5000, 0))
	check(absf(game.cam.fp_yaw + deg_to_rad(Config.FP_YAW_LIMIT_DEG)) < 0.01, "yana bakış sınırlı (boyun)")
	game.cam.preset("back")
	check(game.cam.first_person and absf(game.cam.fp_yaw) < 0.001, "BACK bakışı ortalar")
	game.input.look_mode = true
	for i in 3:
		await get_tree().physics_frame
	check(not game.cam.first_person and game.cam.free_look, "LOOK birinci şahısı kapatır")
	check(game.player.visual._head.visible, "üçüncü şahısta kafa yine görünür")
	game.input.look_mode = false
	for i in 3:
		await get_tree().physics_frame
	game.queue_free()
	await get_tree().process_frame


## Evin içinde eşya taşırken hız yarıya iner, eşya çevirme daha hassas olur.
func _test_home_speed() -> void:
	section("Ev içi taşıma hızı")
	var game := Game.new()
	game.setup(3)
	add_child(game)
	for i in 20:
		await get_tree().physics_frame
	await _grab_item(game)
	check(game.player.is_holding(), "TV alınıyor")
	var speeds := []
	for spot: Vector3 in [Vector3(9.0, 0.05, -2.6), Vector3(game.info.goal_center) + Vector3(0.8, 0.05, 0)]:
		game.player.teleport(spot, PI * 0.5)
		game.player.carry.hold_basis = Basis()
		game.item.global_transform = game.player.carry.target_transform()
		game.item.grace = 1.0
		for i in 5:
			await get_tree().physics_frame
		var vmax := 0.0
		for i in 45:
			game.input.move = Vector2(0, 1)
			await get_tree().physics_frame
			vmax = maxf(vmax, game.player._speed_now)
		game.input.move = Vector2.ZERO
		speeds.append(vmax)
		speeds.append(game.player.in_home)
	check(not speeds[1] and speeds[3], "sokakta evin dışı, odada evin içi algılanıyor")
	check(float(speeds[2]) < float(speeds[0]) * 0.6 and float(speeds[2]) > 0.1, "evde taşıma hızı yarıya iniyor (%.2f → %.2f)" % [speeds[0], speeds[2]])
	check(absf(game.player.carry.fine_mult - Config.HOME_ROTATE_MULT) < 0.001, "evde eşya çevirme daha hassas")
	game.queue_free()
	await get_tree().process_frame


## 6. bölümden sonra: eşya evin içindeki yerine doğru konunca bölüm kazanılır, yuva hasar vermez.
func _test_spot_placement() -> void:
	section("Evin içinde yerine koyma")
	for id in range(6, LevelDB.count() + 1):
		var game := Game.new()
		game.setup(id)
		add_child(game)
		for i in 20:
			await get_tree().physics_frame
		var info: Dictionary = game.info
		var sb: Basis = info.spot_basis
		var yaw := atan2(-(-sb.z).x, -(-sb.z).z)
		# Ters yönde: kazanılmamalı
		game.item.place_on_ground(info.goal_center, yaw + PI)
		for i in 60:
			await get_tree().physics_frame
		check(game.phase != Game.Phase.WON, "bölüm %d: ters konunca kazanılmaz" % id)
		game.item.place_on_ground(info.goal_center, yaw)
		for i in 90:
			await get_tree().physics_frame
		check(game.goal.contains(game.item.global_position), "bölüm %d: eşya yuvada kalıyor" % id)
		check(game.item.durability > 99.0, "bölüm %d: yuva eşyaya hasar vermiyor (%.1f)" % [id, game.item.durability])
		check(game.phase == Game.Phase.WON, "bölüm %d: doğru konunca kazanılır" % id)
		game.queue_free()
		await get_tree().process_frame


func _test_crush() -> void:
	section("Yorulma ve ezilme")
	# Ağır eşya (buzdolabı): güç bitince taşıyıcı ezilir
	var game := Game.new()
	game.setup(15)
	add_child(game)
	for i in 30:
		await get_tree().physics_frame
	await _grab_item(game)
	check(game.player.is_holding(), "buzdolabı sırta alınıyor")
	game.player.stamina = 50.0
	check(game.player.get_fatigue() > 0.4, "yorgunluk dayanıklılıkla artıyor")
	game.player.stamina = 0.01
	for i in 20:
		await get_tree().physics_frame
	check(game.phase == Game.Phase.FAILED, "güç bitince bölüm başarısız")
	check(game.player.visual.crushed, "taşıyıcı buzdolabının altında eziliyor")
	game.queue_free()
	await get_tree().process_frame
	# Hafif eşya (koli): ezilme yok, sadece düşer
	var g2 := Game.new()
	g2.setup(1)
	add_child(g2)
	for i in 30:
		await get_tree().physics_frame
	await _grab_item(g2)
	g2.player.stamina = 0.0
	var old_w = g2.player.level_item.data["weight"]
	g2.player.level_item.data["weight"] = 30.0   # yorulsun ama ezilmesin (< CRUSH_WEIGHT)
	for i in 20:
		await get_tree().physics_frame
	g2.player.level_item.data["weight"] = old_w   # paylaşılan eşya verisini geri yükle
	check(g2.phase == Game.Phase.PLAYING, "hafif eşyada bölüm sürüyor")
	check(not g2.player.visual.crushed and not g2.player.is_holding(), "hafif eşya sadece düşüyor")
	g2.queue_free()
	await get_tree().process_frame


func _test_audio() -> void:
	section("Sesler")
	var t0 := Time.get_ticks_msec()
	while not AudioManager._music_ready and Time.get_ticks_msec() - t0 < 30000:
		await get_tree().process_frame
	for nm: String in ["step0", "thud", "bump", "crack", "shatter", "scrape", "success", "yowl", "squish", "meow", "music"]:
		check(AudioManager._streams.has(nm), "ses üretildi: " + nm)
	var m = AudioManager._streams.get("music")
	check(m is AudioStream and m.get_length() > 10.0, "müzik döngüsü 10 saniyeden uzun")


func _test_gameplay_smoke() -> void:
	section("Oynanış (duman testi)")
	var game := Game.new()
	game.setup(1)
	add_child(game)
	for i in 40:
		await get_tree().physics_frame
	var p := game.player
	check(p.is_on_floor(), "oyuncu zemine iniyor")
	check(game.item.is_settled(), "eşya zemine oturuyor")
	check(game.item.durability >= 99.0, "eşya başlangıçta hasarsız")
	check(game.npc != null and is_instance_valid(game.npc), "ev sahibi oluşturuldu")
	# Efektler: sert temas iz + parça üretmeli, parçalanma parça üretmeli
	var marks_before := game.fx.get_child_count()
	game.fx.on_contact(Vector3(0, 1, 0.01), Vector3(0, 0, 1), Vector3(1, 0, -2), 12.0, true, [Color.RED])
	await get_tree().process_frame
	check(game.fx.get_child_count() > marks_before + 3, "sert çarpma iz, toz ve parça üretiyor")
	game.fx.shatter(game.item.get_debris_parts(), game.item.global_position, Vector3.ZERO)
	await get_tree().physics_frame
	check(game.fx.get_child_count() > marks_before + 8, "parçalanma efekti çalışıyor")
	# Eşyanın yanına git ve al
	var to_item := game.item.global_position - p.global_position
	to_item.y = 0
	p.teleport(game.item.global_position - to_item.normalized() * 1.2 + Vector3(0, 0.05 - game.item.global_position.y, 0), atan2(-to_item.x, -to_item.z))
	for i in 5:
		await get_tree().physics_frame
	game.input.press("interact")
	for i in 30:
		await get_tree().physics_frame
	check(p.is_holding(), "eşya alınabiliyor")
	var t := game.player.carry.target_transform()
	check(game.item.global_position.distance_to(t.origin) < 0.3, "eşya ele geliyor")
	# Binaya doğru yürü
	var start := p.global_position
	game.cam.yaw = PI
	game.input.move = Vector2(0, 1)
	for i in 60:
		game.input.move = Vector2(0, 1)
		await get_tree().physics_frame
	game.input.move = Vector2.ZERO
	check(p.global_position.distance_to(start) > 1.0, "eşyayla yürünebiliyor")
	check(game.item.global_position.distance_to(game.player.carry.target_transform().origin) < 0.6, "eşya oyuncuyu takip ediyor")
	# Döndürme
	game.input.rotate_px = Vector2(150, 0)
	for i in 10:
		await get_tree().physics_frame
	check(game.player.carry.rotated_total_deg > 10.0, "döndürme çalışıyor")
	# Bırak
	game.input.press("interact")
	for i in 90:
		await get_tree().physics_frame
	check(not p.is_holding(), "eşya bırakılabiliyor")
	check(game.item.is_settled(), "bırakılan eşya yere oturuyor")
	check(game.item.durability > 90.0, "yavaşça bırakma hasar vermez (%.1f)" % game.item.durability)
	# Kurtarma
	game.rescue()
	for i in 10:
		await get_tree().physics_frame
	check(p.is_holding() or game.item.is_settled(), "kurtarma sonrası durum tutarlı")
	game.queue_free()
	await get_tree().process_frame
