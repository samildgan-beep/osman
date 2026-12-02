class_name WomanVisual
extends PlayerVisual
## Ev sahibi kadınlar: Blender'da üretilen gerçekçi parçalar (models/women.glb,
## tools/blender/make_women.py) taşıyıcıyla aynı iskelete takılır; animasyon (yürüme, el sallama,
## sevinç, endişe) aynıdır. Her kadının kendi özellikleri vardır: boy, vücut tipi (ince, ortalama,
## kıvrımlı, dolgun), ten rengi, saç modeli ve rengi, göz rengi, ruj, kıyafet, yaş, aksesuar,
## dururken kol duruşu. Gözler, kirpikler ve kaşlar burada eklenir.

const MODEL := "res://models/women.glb"

## Kişiler. body: slim|avg|curvy|plump; hair: long|bob|bun|pony|curly|pixie|scarf;
## bottom: skirt|skirt_long|pants; sleeves: short|long; shoes: slipper|flat|heel.
const PRESETS := [
	{"name": "young_long", "body": "slim", "height": 1.0, "skin": "f1c7a8", "hair": "long", "hair_col": "2a1c14",
	 "eyes": "4a7bb0", "lips": "c0505e", "top": "3f7fd6", "bottom_col": "3f7fd6", "bottom": "skirt", "sleeves": "short",
	 "shoes": "flat", "shoe_col": "2b2b33", "earrings": true, "idle": "", "sway": 1.5},
	{"name": "grandma", "body": "plump", "height": 0.93, "skin": "e8b896", "hair": "bun", "hair_col": "b9b6b1",
	 "eyes": "6b4a2f", "lips": "b0757a", "top": "7a2f3a", "bottom_col": "55603e", "bottom": "skirt_long", "sleeves": "long",
	 "shoes": "slipper", "shoe_col": "9c4f6a", "glasses": true, "apron": "f3efe4", "idle": "clasped", "sway": 1.0,
	 "stoop": 0.14},
	{"name": "curvy_bob", "body": "curvy", "height": 0.98, "skin": "c68e65", "hair": "bob", "hair_col": "7a2e17",
	 "eyes": "4b3a22", "lips": "a83a3f", "top": "ff7b6b", "bottom_col": "263a63", "bottom": "pants", "sleeves": "short",
	 "shoes": "flat", "shoe_col": "1f1f24", "necklace": true, "idle": "hips", "sway": 1.6},
	{"name": "sporty", "body": "slim", "height": 1.04, "skin": "f0c3a0", "hair": "pony", "hair_col": "5a341e",
	 "eyes": "3d6b46", "lips": "c86a6a", "top": "1fa3a3", "bottom_col": "3c5a8c", "bottom": "pants", "sleeves": "short",
	 "shoes": "flat", "shoe_col": "f2f2f2", "idle": "crossed", "sway": 1.25},
	{"name": "scarf", "body": "avg", "height": 0.97, "skin": "d6a07c", "hair": "scarf", "hair_col": "1b1612",
	 "scarf_col": "8e6bb5", "eyes": "3b2a1c", "lips": "b26a66", "top": "e6d6bb", "bottom_col": "2b355c",
	 "bottom": "skirt_long", "sleeves": "long", "shoes": "slipper", "shoe_col": "6b4c3b", "idle": "clasped", "sway": 1.1},
	{"name": "curly", "body": "slim", "height": 1.03, "skin": "6b4430", "hair": "curly", "hair_col": "15110e",
	 "eyes": "2b1d14", "lips": "8e3b46", "top": "f2c230", "bottom_col": "f2c230", "bottom": "skirt", "sleeves": "short",
	 "shoes": "heel", "shoe_col": "b3262f", "earrings": true, "idle": "hips", "sway": 1.6},
	{"name": "glasses_pixie", "body": "avg", "height": 1.0, "skin": "f3d0b4", "hair": "pixie", "hair_col": "d9b56b",
	 "eyes": "5b8fb8", "lips": "c4706f", "top": "3f8f5a", "bottom_col": "6d6d72", "bottom": "skirt", "sleeves": "long",
	 "shoes": "flat", "shoe_col": "3a2b22", "glasses": true, "idle": "crossed", "sway": 1.3},
	{"name": "granny_white", "body": "slim", "height": 0.94, "skin": "ecc3a5", "hair": "pixie", "hair_col": "e4e1dc",
	 "eyes": "6a7d8f", "lips": "b98382", "top": "a58cc4", "bottom_col": "5a5a64", "bottom": "skirt_long", "sleeves": "long",
	 "shoes": "slipper", "shoe_col": "4a5d7a", "glasses": true, "necklace": true, "idle": "clasped", "sway": 1.0,
	 "stoop": 0.18},
	{"name": "cook", "body": "plump", "height": 0.97, "skin": "a26a45", "hair": "bun", "hair_col": "120e0c",
	 "eyes": "2e1f15", "lips": "9a4a48", "top": "c8323a", "bottom_col": "1d1d22", "bottom": "pants", "sleeves": "short",
	 "shoes": "slipper", "shoe_col": "2d6a8f", "apron": "f1c75b", "idle": "hips", "sway": 1.3},
	{"name": "redhead", "body": "curvy", "height": 1.01, "skin": "f6d3bf", "hair": "long", "hair_col": "a5401c",
	 "eyes": "4f7d4a", "lips": "b8333f", "top": "2f8a5e", "bottom_col": "2f8a5e", "bottom": "skirt", "sleeves": "short",
	 "shoes": "heel", "shoe_col": "1d1d1f", "necklace": true, "idle": "", "sway": 1.6},
]

## Fabrika ustabaşı: baret, yansıtıcı yelek, iş pantolonu.
const FOREMAN := {"name": "foreman", "body": "avg", "height": 1.01, "skin": "c99271", "hair": "pony", "hair_col": "2a1d15",
	"eyes": "3a2a1c", "lips": "a4605c", "top": "6f747d", "bottom_col": "2d3a52", "bottom": "pants", "sleeves": "long",
	"shoes": "flat", "shoe_col": "3b2a1e", "vest": true, "hardhat": true, "idle": "hips", "sway": 1.2}

static var _meshes := {}
var preset: Dictionary = PRESETS[0]


## Blender modelindeki parçalar (ad → Mesh), bir kez yüklenir.
static func meshes() -> Dictionary:
	if _meshes.is_empty() and ResourceLoader.exists(MODEL):
		var sc := load(MODEL) as PackedScene
		if sc != null:
			var inst := sc.instantiate()
			for n in inst.find_children("*", "MeshInstance3D", true, false):
				_meshes[str(n.name)] = (n as MeshInstance3D).mesh
			inst.free()
	return _meshes


static func available() -> bool:
	return meshes().has("head")


func _init(p: Dictionary = {}) -> void:
	if not p.is_empty():
		preset = p
	shoulder_half = 0.172 * (1.08 if str(preset.get("body", "avg")) == "plump" else 1.0)
	hip_sway = float(preset.get("sway", 1.4))
	stoop = float(preset.get("stoop", 0.0))
	idle_arms = str(preset.get("idle", ""))


func _make_materials() -> void:
	var p := preset
	_mats.skin = _mat(Color(str(p.get("skin", "e8b896"))), 0.5)
	_mats.hair = _mat(Color(str(p.get("hair_col", "2a1c14"))), 0.55)
	_mats.hair.specular_mode = BaseMaterial3D.SPECULAR_SCHLICK_GGX
	_mats.top = _mat(Color(str(p.get("top", "3f7fd6"))), 0.85)
	_mats.bottom = _mat(Color(str(p.get("bottom_col", "263a63"))), 0.85)
	_mats.shoe = _mat(Color(str(p.get("shoe_col", "2b2b33"))), 0.5)
	_mats.lips = _mat(Color(str(p.get("lips", "b8606a"))), 0.35)
	_mats.white = _mat(Color("f7f5f0"), 0.25)
	_mats.iris = _mat(Color(str(p.get("eyes", "4b3a22"))), 0.25)
	_mats.pupil = _mat(Color("101010"), 0.15)
	_mats.lash = _mat(Color("1a1412"), 0.6)
	_mats.brow = _mat(Color(str(p.get("hair_col", "2a1c14"))).darkened(0.25), 0.8)
	_mats.gold = _mat(Color("d9b44a"), 0.25)
	_mats.gold.metallic = 0.9
	_mats.glasses = _mat(Color("2a2420"), 0.3)
	_mats.apron = _mat(Color(str(p.get("apron", "f3efe4"))), 0.9)
	_mats.scarf = _mat(Color(str(p.get("scarf_col", "8e6bb5"))), 0.9)
	_mats.vest = _mat(Color("ff7a1a"), 0.7)
	_mats.reflect = _mat(Color("e9ecef"), 0.2)
	_mats.reflect.metallic = 0.6
	_mats.hardhat = _mat(Color("f2c230"), 0.35)


func _after_build() -> void:
	scale = Vector3.ONE * float(preset.get("height", 1.0))


## Kıyafet sistemi taşıyıcıya özgüdür; kadınlarda görünüm kişi tanımından gelir.
func apply_outfit(_o: Dictionary) -> void:
	pass


func _part(parent: Node3D, mesh_name: String, mat_key: String) -> MeshInstance3D:
	var m: Mesh = meshes().get(mesh_name)
	if m == null:
		push_warning("WomanVisual: parça yok: " + mesh_name)
		return null
	var mi := MeshInstance3D.new()
	mi.name = mesh_name
	mi.mesh = m
	mi.material_override = _mats[mat_key]
	parent.add_child(mi)
	return mi


func _build_meshes() -> void:
	var p := preset
	var body := str(p.get("body", "avg"))
	var bottom := str(p.get("bottom", "skirt"))
	var pants := bottom == "pants"
	# Kalça genişliği (bacaklar): dolgun/kıvrımlı vücutta biraz açık
	var hx := {"slim": 0.085, "avg": 0.09, "curvy": 0.098, "plump": 0.104}.get(body, 0.09) as float
	_hip_l.position.x = -hx
	_hip_r.position.x = hx

	# --- Kalça, etek/pantolon, bacaklar, ayaklar
	_part(_hips, "pelvis_" + body, "bottom" if pants else "top")
	if not pants:
		_part(_hips, bottom, "bottom")
	for hip: Node3D in [_hip_l, _hip_r]:
		var knee: Node3D = _knee_l if hip == _hip_l else _knee_r
		var ankle: Node3D = _ankle_l if hip == _hip_l else _ankle_r
		_part(hip, "thigh_" + body, "bottom" if pants else "skin")
		_part(knee, "shin_" + body, "bottom" if pants else "skin")
		match str(p.get("shoes", "flat")):
			"slipper":
				_part(ankle, "foot", "skin")
				_part(ankle, "slipper_sole", "shoe")
				_part(ankle, "slipper_band", "shoe")
			"heel":
				_part(ankle, "foot", "skin")
				_part(ankle, "shoe_flat", "shoe")
				_part(ankle, "heel", "shoe")
			_:
				_part(ankle, "foot", "skin")
				_part(ankle, "shoe_flat", "shoe")
	if p.has("apron"):
		var ap := _part(_hips, "apron_skirt", "apron")
		if pants and ap != null:
			ap.scale = Vector3(0.82, 1.0, 0.72)      # etek yok: önlük bacaklara yakın durur
		_part(_torso, "apron_bib_" + body, "apron")

	# --- Gövde, boyun, kollar
	_part(_torso, "torso_" + body, "top")
	_neck = _part(_torso, "neck", "skin")
	if bool(p.get("necklace", false)):
		_part(_torso, "necklace", "gold")
	if bool(p.get("vest", false)):
		_part(_torso, "vest", "vest")
		_part(_torso, "vest_stripes", "reflect")
	var long_sleeves := str(p.get("sleeves", "short")) == "long"
	for sh: Node3D in [_sh_l, _sh_r]:
		var el: Node3D = _el_l if sh == _sh_l else _el_r
		_part(sh, "upper_arm", "top" if long_sleeves else "skin")
		_part(sh, "sleeve_long" if long_sleeves else "sleeve_short", "top")
		_part(el, "forearm", "skin")
		if long_sleeves:
			_part(el, "cuff", "top")
		_part(el, "hand", "skin")

	# --- Baş: yüz, gözler, kirpikler, kaşlar, saç / başörtüsü, aksesuar
	_head.position.y = 0.615            # kadınlarda boyun biraz daha kısa
	_part(_head, "head", "skin")
	_part(_head, "nose", "skin")
	_part(_head, "ears", "skin")
	_part(_head, "lips", "lips")
	for side: float in [-1.0, 1.0]:
		var ex := side * 0.035
		_sphere(_head, 0.0132, Vector3(ex, 0.133, -0.082), "white", Vector3(1.3, 0.88, 1.0))       # göz akı
		_sphere(_head, 0.0078, Vector3(ex, 0.133, -0.0918), "iris")                                 # iris
		_sphere(_head, 0.0039, Vector3(ex, 0.133, -0.098), "pupil")                                 # göz bebeği
		_sphere(_head, 0.0016, Vector3(ex - 0.003, 0.136, -0.0995), "white")                       # ışık yansıması
		# Üst kirpik çizgisi (kapak kenarı) ve dışa kalkık kirpik ucu
		_box(_head, Vector3(0.033, 0.0028, 0.006), Vector3(ex + side * 0.001, 0.1452, -0.0935), "lash", Vector3(0.3, 0, side * -0.08))
		_box(_head, Vector3(0.008, 0.003, 0.004), Vector3(ex + side * 0.018, 0.1465, -0.09), "lash", Vector3(0, 0, side * 0.55))
		# Kemerli kaş: iç kısım hafif yükselir, dış kısım aşağı iner (yumuşak ifade)
		_capsule(_head, 0.0028, 0.026, Vector3(side * 0.026, 0.1605, -0.0955), "brow", Vector3(0, 0, PI * 0.5 + side * 0.14))
		_capsule(_head, 0.0024, 0.024, Vector3(side * 0.047, 0.1615, -0.0905), "brow", Vector3(0, 0, PI * 0.5 - side * 0.38))
	var hair := str(p.get("hair", "long"))
	match hair:
		"long":
			_part(_head, "hair_long", "hair")
			_part(_head, "hair_long_front", "hair")
		"bob":
			_part(_head, "hair_bob", "hair")
		"bun":
			_part(_head, "hair_cap", "hair")
			_part(_head, "hair_bun", "hair")
		"pony":
			_part(_head, "hair_cap", "hair")
			_part(_head, "hair_pony", "hair")
		"curly":
			_part(_head, "hair_curly", "hair")
		"pixie":
			_part(_head, "hair_pixie", "hair")
		"scarf":
			_part(_head, "scarf", "scarf")
			_part(_torso, "scarf_drape", "scarf").position = Vector3(0, 0.615, 0)
	if bool(p.get("glasses", false)):
		_part(_head, "glasses", "glasses")
	if bool(p.get("earrings", false)) and hair != "scarf":
		_part(_head, "earrings", "gold")
	if bool(p.get("hardhat", false)):
		_part(_head, "hardhat", "hardhat")


## Seviyeye göre kişi (her bölümde farklı bir kadın); fabrikada ustabaşı.
static func preset_for(level_id: int, factory: bool) -> Dictionary:
	if factory:
		return FOREMAN
	return PRESETS[(maxi(level_id, 1) - 1) % PRESETS.size()]
