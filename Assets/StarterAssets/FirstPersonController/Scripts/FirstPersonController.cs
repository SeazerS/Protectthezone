using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Player")]
        [Tooltip("Move speed of the character in m/s")]
        public float MoveSpeed = 4.0f;
        [Tooltip("Sprint speed of the character in m/s")]
        public float SprintSpeed = 6.0f;
        [Tooltip("Rotation speed of the character")]
        public float RotationSpeed = 1.0f;
        [Tooltip("Acceleration and deceleration")]
        public float SpeedChangeRate = 10.0f;

        [Space(10)]
        [Tooltip("The height the player can jump")]
        public float JumpHeight = 1.2f;
        [Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
        public float Gravity = -15.0f;

        [Space(10)]
        [Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
        public float JumpTimeout = 0.1f;
        [Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
        public float FallTimeout = 0.15f;

        [Header("Player Grounded")]
        [Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
        public bool Grounded = true;
        [Tooltip("Useful for rough ground")]
        public float GroundedOffset = -0.14f;
        [Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
        public float GroundedRadius = 0.5f;
        [Tooltip("What layers the character uses as ground")]
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CinemachineCameraTarget;
        [Tooltip("How far in degrees can you move the camera up")]
        public float TopClamp = 90.0f;
        [Tooltip("How far in degrees can you move the camera down")]
        public float BottomClamp = -90.0f;

        // cinemachine
        private float _cinemachineTargetPitch;

        // player
        private float _speed;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private float _terminalVelocity = 53.0f;

        // timeout deltatime
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;


#if ENABLE_INPUT_SYSTEM
        private PlayerInput _playerInput;
#endif
        private CharacterController _controller;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;

        private const float _threshold = 0.01f;

        private bool IsCurrentDeviceMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return _playerInput.currentControlScheme == "KeyboardMouse";
#else
				return false;
#endif
            }
        }

        private void Awake()
        {
            // get a reference to our main camera
            if (_mainCamera == null)
            {
                _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            }

            // Silahlarin kamera geri tepmesi (nisan kalkisi + darbe), CameraRotation bakisa ekler.
            _tepme = GetComponent<KameraTepmesi>();
            if (_tepme == null) _tepme = gameObject.AddComponent<KameraTepmesi>();
            // dürbünde hassasiyet
            _nisan = GetComponent<NisanYardimi>();
            if (_nisan == null) _nisan = gameObject.AddComponent<NisanYardimi>();
        }

        private KameraTepmesi _tepme;
        private NisanYardimi _nisan;
        private Vector3 _hedefKonumu;
        private bool _konumYazildi;

        private void Start()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
            _playerInput = GetComponent<PlayerInput>();
#else
			Debug.LogError( "Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

            // reset our timeouts on start
            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;

            // Kamera hedefi artik her karede yaziliyor: sahnedeki baslangic egimi korunsun (ilk karede sicramasin).
            if (CinemachineCameraTarget != null)
            {
                float x = CinemachineCameraTarget.transform.localEulerAngles.x;
                _cinemachineTargetPitch = x > 180f ? x - 360f : x;
                _hedefKonumu = CinemachineCameraTarget.transform.localPosition;
            }
        }

        private void Update()
        {
            if (GameManager.isGamePaused) return;

            JumpAndGravity();
            GroundedCheck();
            Move();
        }

        private void LateUpdate()
        {
            if (GameManager.isGamePaused) return;

            CameraRotation();
        }

        private void GroundedCheck()
        {
            // set sphere position, with offset
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
        }

        // Silah scriptlerinin okuyacagi: yururken/kosarken/zipliyorken true.
        public bool IsMoving => _input.move != Vector2.zero || !Grounded;
        // onarım ve zafer sahnesinde yürüme / zıplama yok
        bool HareketKilitli => JeneratorOnarim.HareketKilidi || ZaferSahnesi.Aktif;
        // bakış eğimi (zafer sahnesi son zombiye çevirir)
        public float Egim { get => _cinemachineTargetPitch; set => _cinemachineTargetPitch = value; }

        private void CameraRotation()
        {
            _rotationVelocity = 0f;
            // if there is an input
            // farede eşik yok: yavaş ince hareketler (dürbünde düzeltme) atılmasın; eşik sadece çubuk kayması için
            if (!ZaferSahnesi.Aktif && _input.look.sqrMagnitude >= (IsCurrentDeviceMouse ? 1e-8f : _threshold))
            {
                //Don't multiply mouse input by Time.deltaTime
                float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;

                float temel = RotationSpeed * SettingsManager.mouseSensitivity;
                float hassasiyet = temel * (_nisan != null ? _nisan.Carpan(_input.look * temel * deltaTimeMultiplier) : 1f);
                float egim = _input.look.y * hassasiyet * deltaTimeMultiplier;
                _cinemachineTargetPitch += egim;
                _rotationVelocity = _input.look.x * hassasiyet * deltaTimeMultiplier;
                if (_tepme != null) _tepme.OyuncuBakti(egim, _rotationVelocity);
            }

            // Silah geri tepmesi: nisan kalkisi bakisa eklenir (yukari = egim azalir), darbe sadece kameraya.
            Vector3 darbe = Vector3.zero;
            if (_tepme != null)
            {
                Vector2 kalkis = _tepme.Tuket(Time.deltaTime);
                _cinemachineTargetPitch -= kalkis.x;
                _rotationVelocity += kalkis.y;
                // adım salınımı da görünen sarsmaya eklenir (HareketHissi, 21.11)
                darbe = _tepme.Darbe + _tepme.EkDarbe + _tepme.IncelemeBakis;
            }

            // clamp our pitch rotation
            // Tam dikey bakista (+-90) kamera/donus tekillesir; 1 derece payla onu onluyoruz.
            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, Mathf.Max(BottomClamp, -89f), Mathf.Min(TopClamp, 89f));

            // Update Cinemachine camera target pitch
            float gorunenEgim = Mathf.Clamp(_cinemachineTargetPitch - darbe.x, -89f, 89f);
            CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(gorunenEgim, darbe.y, darbe.z);

            // ağır silahta kamera omuza itiliyor; bitince eski yerine bir kez yazıp bırakıyoruz
            if (_tepme != null)
            {
                Vector3 ofset = _tepme.KonumOfseti + _tepme.EkKonum;
                bool itik = ofset.sqrMagnitude > 1e-10f;
                if (itik || _konumYazildi)
                    CinemachineCameraTarget.transform.localPosition = _hedefKonumu + (itik ? CinemachineCameraTarget.transform.localRotation * ofset : Vector3.zero);
                _konumYazildi = itik;
            }

            // rotate the player left and right
            if (_rotationVelocity != 0f) transform.Rotate(Vector3.up * _rotationVelocity);
        }

        // shift ile koşu (18.11): ileri giderken; ateş / nişan tuşu, dürbün, bomba, onarım kesiyor, bırakınca silah kalkana kadar kısa bekleme
        public bool Kosuyor { get; private set; }
        private float _kosuEngelBitis;

        // 19.11: koşu yorgunluğu. Dolu nefesle KosuSuresi kadar koşulur, sonra tükenir; durunca (ToparlanmaGecikmesi sonra) dolar,
        // tükenince YorgunEsigi'ne dolana kadar shift işlemez. Şarjör değişirken koşu yok, koşarken şarjör değişmez (SilahTemel)
        [Header("Kosu yorgunlugu (19.11)")]
        [Tooltip("Dolu nefesle kesintisiz kosu suresi (sn).")]
        public float KosuSuresi = 7f;
        [Tooltip("Bostan dolmasi (sn).")]
        public float ToparlanmaSuresi = 11f;
        [Tooltip("Kosu birakilinca dolmaya baslamadan once bekleme (sn).")]
        public float ToparlanmaGecikmesi = 0.8f;
        [Tooltip("Tukenince bu orana dolana kadar kosulamaz.")]
        public float YorgunEsigi = 0.35f;
        public float Dayaniklilik { get; private set; } = 1f;
        public bool Yorgun { get; private set; }
        // HUD / silah nefesi için yumuşatılmış yorgunluk (0..1)
        public float Yorgunluk { get; private set; }
        private float _sonKosu = -10f;
        public static FirstPersonController Aktif { get; private set; }
        public static bool KosuyorMu => Aktif != null && Aktif.Kosuyor;
        public static bool YorgunMu => Aktif != null && Aktif.Yorgun;
        // HUD koşu çubuğu dolu değilken / koşarken görünür
        public static float DayaniklilikOrani => Aktif != null ? Aktif.Dayaniklilik : 1f;

        private void OnEnable() { Aktif = this; }
        private void OnDisable() { if (Aktif == this) Aktif = null; }

        bool KosuIstegi()
        {
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1)) _kosuEngelBitis = Time.time + 0.3f;
            return _input.sprint && _input.move.y > 0.25f && Time.time >= _kosuEngelBitis && !HareketKilitli
                   && Sniper.ZoomOrani <= 1.01f && !BombaAtici.Mesgul && !JeneratorOnarim.Mesgul
                   && !Yorgun && Dayaniklilik > 0f && !SilahTemel.SarjorDegisiyorMu;
        }

        // boss kükremesi (20.11): korkuyla nefes kesilir; sıfıra inerse yorgun (YorgunEsigi'ne dolana kadar koşamaz)
        public void NefesKes(float oran)
        {
            if (oran <= 0f) return;
            Dayaniklilik = Mathf.Max(0f, Dayaniklilik - oran);
            _sonKosu = Time.time;
            if (Dayaniklilik <= 0f) { Yorgun = true; Kosuyor = false; }
        }

        // boss kükremesi (21.11): korkuyla bacaklar ağırlaşır; sürenin son saniyesinde hız yumuşakça geri gelir
        float _yavasBitis = -10f, _yavasCarpan = 1f, _yavasSure = 1f;
        public float HizCarpani
        {
            get
            {
                float kalan = _yavasBitis - Time.time;
                if (kalan <= 0f) return 1f;
                return Mathf.Lerp(1f, _yavasCarpan, Mathf.Clamp01(kalan / Mathf.Min(1f, _yavasSure)));
            }
        }
        public bool Yavas => Time.time < _yavasBitis;

        public void Yavaslat(float sure, float carpan)
        {
            if (sure <= 0f || carpan >= 1f) return;
            float bitis = Time.time + sure;
            // süren daha güçlü ve daha uzun yavaşlama kalır
            if (bitis < _yavasBitis && carpan >= _yavasCarpan) return;
            _yavasBitis = bitis;
            _yavasCarpan = Mathf.Clamp(carpan, 0.2f, 1f);
            _yavasSure = sure;
        }

        // koşarken nefes tükenir, durunca dolar
        void YorgunlukGuncelle(float dt, bool harcar)
        {
            if (harcar)
            {
                _sonKosu = Time.time;
                Dayaniklilik = Mathf.Max(0f, Dayaniklilik - dt / Mathf.Max(0.1f, KosuSuresi));
                // tükenince aynı karede koşu pozu da bıraksın
                if (Dayaniklilik <= 0f) { Yorgun = true; Kosuyor = false; }
            }
            else if (Time.time >= _sonKosu + ToparlanmaGecikmesi)
            {
                Dayaniklilik = Mathf.Min(1f, Dayaniklilik + dt / Mathf.Max(0.1f, ToparlanmaSuresi));
                if (Yorgun && Dayaniklilik >= YorgunEsigi) Yorgun = false;
            }
            Yorgunluk = Mathf.MoveTowards(Yorgunluk, Yorgun ? 1f : 0f, dt * (Yorgun ? 2.5f : 0.8f));
        }

        private void Move()
        {
            // set target speed based on move speed, sprint speed and if sprint is pressed
            bool kos = KosuIstegi();
            float targetSpeed = (kos ? SprintSpeed : MoveSpeed) * HizCarpani;
            // 21.11: geri geri ve yan yan yürümek biraz yavaş (ağırlık hissi); koşu zaten ileri
            if (_input.move.y < -0.1f) targetSpeed *= 0.8f;
            else if (Mathf.Abs(_input.move.x) > 0.5f && _input.move.y < 0.5f) targetSpeed *= 0.9f;

            // a simplistic acceleration and deceleration designed to be easy to remove, replace, or iterate upon

            // note: Vector2's == operator uses approximation so is not floating point error prone, and is cheaper than magnitude
            // if there is no input, set the target speed to 0
            if (_input.move == Vector2.zero) targetSpeed = 0.0f;
            // jeneratör onarılırken yerinde durur
            if (HareketKilitli) targetSpeed = 0.0f;

            // a reference to the players current horizontal velocity
            // (CharacterController.velocity yerine kendi olctugumuz hiz: disaridan itilme/kayma buraya
            // karisirsa hiz her karede kendini besleyip buyuyor, ayrintisi asagida.)
            float currentHorizontalSpeed = _olculenYatayHiz;

            float speedOffset = 0.1f;
            float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

            // accelerate or decelerate to target speed
            if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                // creates curved result rather than a linear one giving a more organic speed change
                // note T in Lerp is clamped, so we don't need to clamp our speed
                // 21.11: durmak hızlanmaktan biraz çabuk (ayağını basıp durur), kalkış hafif ağır
                float oran = targetSpeed < currentHorizontalSpeed ? SpeedChangeRate * 1.5f : SpeedChangeRate * 0.9f;
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * oran);

                // round speed to 3 decimal places
                _speed = Mathf.Round(_speed * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            // normalise input direction
            Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

            // note: Vector2's != operator uses approximation so is not floating point error prone, and is cheaper than magnitude
            // if there is a move input rotate player when the player is moving
            if (_input.move != Vector2.zero)
            {
                // move
                inputDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
            }

            // move the player
            Vector3 oncekiKonum = transform.position;
            _controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);

            // Bu script yatayda en fazla (_speed * deltaTime) kadar yer degistirtir, tusa basilmiyorsa hic.
            // Konum bundan FAZLA degistiyse bunu disaridan bir sey (ust uste binen carpistirici...) itmistir:
            // tusa basmadan kayma, basinca da normalden hizli gitme budur. Ustelik CharacterController.velocity
            // itmeyi de icerdiginden bir sonraki karede _speed o buyuk hizdan baslayip kendini besliyordu.
            // Fazlayi geri alip gercekten gidilen hizi kendimiz olcuyoruz; nedeni Console'a yaziyoruz.
            Vector3 yatayKayma = transform.position - oncekiKonum;
            yatayKayma.y = 0f;

            float istenenMesafe = _input.move == Vector2.zero || HareketKilitli ? 0f : _speed * Time.deltaTime;
            float izinliMesafe = istenenMesafe + Mathf.Max(0.002f, istenenMesafe * 0.02f);
            if (yatayKayma.sqrMagnitude > izinliMesafe * izinliMesafe)
            {
                Vector3 kalacak = yatayKayma.normalized * istenenMesafe;
                Vector3 geriAlinacak = yatayKayma - kalacak;
                KaymaTeshisiYaz(geriAlinacak);
                _controller.enabled = false;           // CharacterController'da konumu geri almanin guvenli yolu
                transform.position -= geriAlinacak;
                _controller.enabled = true;
                yatayKayma = kalacak;
            }

            _olculenYatayHiz = yatayKayma.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            // gerçekten hızlanınca koşu pozu (duvara dayanıp yerinde koşmasın)
            Kosuyor = kos && Grounded && _olculenYatayHiz > MoveSpeed * 0.9f;
            // nefes havada da harcanır: zıplaya zıplaya koşmak bedavaydı
            YorgunlukGuncelle(Time.deltaTime, kos && _olculenYatayHiz > MoveSpeed * 0.9f);
        }

        // Son karede gercekten gidilen yatay hiz (m/s); disaridan itilme cikarilmis.
        private float _olculenYatayHiz;
        private int _kaymaLogSayisi;

        // Ilk birkac kayma icin: ne kadar, hangi bakis acisinda, kapsulle ic ice hangi carpistiricilar var.
        private void KaymaTeshisiYaz(Vector3 kayma)
        {
            if (_kaymaLogSayisi >= 5) return;
            _kaymaLogSayisi++;

            string ic = "";
            float r = _controller.radius;
            float yarim = Mathf.Max(0f, _controller.height * 0.5f - r);
            Vector3 merkez = transform.TransformPoint(_controller.center);
            Collider[] cevre = Physics.OverlapCapsule(merkez + Vector3.up * yarim, merkez - Vector3.up * yarim, r + 0.05f,
                                                      ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider c in cevre)
            {
                if (c.transform.IsChildOf(transform) || c.transform == transform) continue;
                ic += c.name + " (" + c.transform.root.name + "), ";
            }

            float pitch = CinemachineCameraTarget != null ? CinemachineCameraTarget.transform.localEulerAngles.x : 0f;
            Debug.LogWarning("[Kayma engellendi] istenenden fazla yatay yer degistirme " + (kayma.magnitude * 1000f).ToString("F1") +
                             " mm | tus basili: " + (_input.move != Vector2.zero) + " | bakis acisi (pitch) " + pitch.ToString("F0") +
                             " | kapsulle ic ice: " + (ic.Length > 0 ? ic : "(yok)"));
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                // reset the fall timeout timer
                _fallTimeoutDelta = FallTimeout;

                // stop our velocity dropping infinitely when grounded
                if (_verticalVelocity < 0.0f)
                {
                    _verticalVelocity = -2f;
                }

                // Jump (onarırken zıplanmaz)
                if (HareketKilitli) _input.jump = false;
                if (_input.jump && _jumpTimeoutDelta <= 0.0f)
                {
                    // the square root of H * -2 * G = how much velocity needed to reach desired height
                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                }

                // jump timeout
                if (_jumpTimeoutDelta >= 0.0f)
                {
                    _jumpTimeoutDelta -= Time.deltaTime;
                }
            }
            else
            {
                // reset the jump timeout timer
                _jumpTimeoutDelta = JumpTimeout;

                // fall timeout
                if (_fallTimeoutDelta >= 0.0f)
                {
                    _fallTimeoutDelta -= Time.deltaTime;
                }

                // if we are not grounded, do not jump
                _input.jump = false;
            }

            // apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
            if (_verticalVelocity < _terminalVelocity)
            {
                _verticalVelocity += Gravity * Time.deltaTime;
            }
        }

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnDrawGizmosSelected()
        {
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (Grounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;

            // when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
            Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
        }
    }
}