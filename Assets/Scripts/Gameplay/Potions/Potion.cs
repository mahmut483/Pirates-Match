using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Match3.Gameplay.Potions
{
    public class Potion : MonoBehaviour
    {

        [SerializeField] private PotionType potionType;   // prefab'da atanır; serialize adı değişmez
        private PotionType originalPotionType;

        public PotionType PotionType => potionType;
        public int XIndex { get; private set; }
        public int YIndex { get; private set; }
        public Vector2Int Cell => new(XIndex, YIndex);

        // Hareket bitene kadar true; tahta bu taşı eşleşmeye ve refill'e katmaz.
        public bool IsMoving => isMoving || IsMerging;
        private bool isMoving;

        // Birleşmenin ortasındaki taş (süper eşleşmede korunan taş, birleşen iki özel
        // taş) kilitlidir: eşleşmez, takas edilmez, patlamalardan etkilenmez.
        public bool IsMerging { get; private set; }

        private const float SwapDuration = .12f;

        [Header("Düşüş hareketi")]
        [Tooltip("Düşüşün BAŞLANGIÇ hızı (birim/sn). Bir hücre 0.575 birim.")]
        [SerializeField, Min(0.01f)] private float fallSpeed = 2.7f;

        [Tooltip("Düşerken saniyede kazanılan hız. Uzun düşüşler belirgin hızlanır.")]
        [SerializeField, Min(0f)] private float fallGravity = 16.1f;

        [Tooltip("Düşüşün aşamayacağı üst hız.")]
        [SerializeField, Min(0.01f)] private float maxFallSpeed = 12f;

        [Tooltip("Hızlı düşen taş Y'de bu kadar uzar, X'te neredeyse aynı oranda incelir. Hızla büyür.")]
        [SerializeField, Range(0f, 0.3f)] private float airStretch = 0.04f;

        // Esnemenin ve inişin tam şiddete ulaştığı hız (birim/sn): dört hücrelik düşüş.
        private const float FullImpactSpeed = 9.4f;

        [Header("İniş")]
        [Tooltip("Değdiği anda Y ekseninde basılma oranı. İki kare sürer, alt kenar yerinden oynamaz.")]
        [SerializeField, Range(0f, 0.1f)] private float landingSquash = 0.03f;

        [Tooltip("Dört hücrelik düşüşten sonra taşın kalkıp oturduğu yükseklik (birim). Bir hücre 0.575.")]
        [SerializeField, Min(0f)] private float landingBounce = 0.021f;

        [Tooltip("Kalkıp oturmanın süresi.")]
        [SerializeField, Min(0.01f)] private float landingDuration = 0.22f;

        [SerializeField] private GameObject selectedVisual;

        // Özel taşın 3D modeli havuzdan gelir; sıradan taş model taşımaz. Roket + bomba
        // birleşmesinde taş ikisini birden gösterir.
        private readonly List<SpecialModel> models = new();
        private SpecialModelPool modelPool;

        // Dikey roket sütun temizler; SpecialChain ateşlerken buna bakar.
        public bool IsVerticalRocket { get; private set; }

        // Taşın kendi sprite'ı, potionVisual adlı ÇOCUKTA. Kök konumu, mantığı ve
        // koddan sürülen ölçeği (düşüş, iniş, küçülme) taşır.
        //
        // Özel taşa dönüşünce gizlenir: modelin saydam kenarlarından alttaki renk
        // sızmasın diye. Boş bırakılırsa ilk bulunan çocuk sprite'ı alınır.
        [Tooltip("Taşın sprite'ını taşıyan çocuk. Boşsa hiyerarşideki ilk SpriteRenderer.")]
        [SerializeField] private SpriteRenderer potionVisual;

        [Header("Takas dumanı")]
        [SerializeField] private GameObject swapSmoke;

        [Tooltip("Dumanın taşı yakalama hızı. Düşük değer = taş daha çok öne geçer.")]
        [SerializeField, Min(0.1f)] private float smokeFollow = 14f;

        [Tooltip("Duman hareket YÖNÜNDE bu kadar uzar, dik eksende aynı oranda incelir.")]
        [SerializeField, Min(1f)] private float smokeGrow = 1.6f;

        [Tooltip("Dumanın taşın arkasında kalma mesafesi (taşın local birimi).")]
        [SerializeField, Min(0f)] private float smokeTrail = 1f;

        // Prefabdaki duruş. Takasta dünya konumu elle sürüldüğü için
        // bitişte buraya geri konur.
        private Vector3 swapSmokeHome;
        private Vector3 swapSmokeHomeScale;
        private Quaternion swapSmokeHomeRot;

        // Takas yönüne göre hesaplanan dönüş; duman hareketin tersinde kalır.
        private Quaternion swapSmokeRot = Quaternion.identity;

        [Header("Eşleşme")]
        [Tooltip("Eşleşen taşın kırılmadan önceki küçülme süresi.")]
        [SerializeField, Min(0f)] private float matchShrinkDuration = 0.09f;

        [Tooltip("Taş bu ölçeğe inince kaybolur ve yerini kırılma efekti alır.")]
        [SerializeField, Range(0f, 1f)] private float matchShrinkScale = 0.5f;

        // Prefabdaki ölçek. Küçülme hep bunun üzerine uygulanır ki havuzdan
        // çıkan taş bir öncekinin ölçeğini taşımasın.
        private Vector3 baseScale;

        // Çalışan hareket coroutine'i. Yeni hedef verilmeden önce durdurulur.
        private Coroutine moveRoutine;

        // İniş yaylanması; hareketten bağımsızdır.
        private Coroutine landingRoutine;

        // Yaylanmanın döneceği yer. Yerel, çünkü Cannon o sırada tahtayı kaydırabilir.
        private Vector3 landingRest;

        // Taşın hücresine değdiği an; düşerken sonsuz. Cascade taşı bundan kısa bir süre
        // sonra eşleştirir, yoksa inişi görülmeden kırılır. Yaylanmanın bitmesi beklenmez.
        public float SettledAt { get; private set; } = float.NegativeInfinity;

        // Süren düşüş. Taş havadayken altı yeniden boşalırsa yalnızca hedef değişir,
        // hızı korunur; yoksa havada durup yeniden başlardı. Hedef yereldir, çünkü Cannon o
        // sırada tahtayı kaydırabilir.
        private bool isFalling;
        private Vector3 fallTarget;
        private float fallVelocity;
        private Potion fallBelow;
        private float fallSpacing;

        private void Awake()
        {
            originalPotionType = potionType;
            baseScale = transform.localScale;

            if (swapSmoke != null)
            {
                swapSmokeHome = swapSmoke.transform.localPosition;
                swapSmokeHomeScale = swapSmoke.transform.localScale;
                swapSmokeHomeRot = swapSmoke.transform.localRotation;
            }

            if (potionVisual == null) potionVisual = GetComponentInChildren<SpriteRenderer>();
        }

        public void SetSelectedVisual(bool isPressing)
        {
            // Özel taşlarda (bomba, roket) çerçeve gösterilmez: çerçeve mücevher
            // boyutunda ve özel görselin arkasında kalıyor.
            if (selectedVisual != null) selectedVisual.SetActive(isPressing && !potionType.IsSpecial());
        }


        // Taş her havuza dönüşünde artar. Beklerken elde tutulan bir referansın hâlâ
        // aynı taşı gösterip göstermediği buradan anlaşılır.
        public int PoolVersion { get; private set; }

        public void SetIndices(int x, int y)
        {
            XIndex = x;
            YIndex = y;
        }

        // Takas hareketi; taş arkasında duman izi bırakır.
        public void MoveToTarget(Vector2 targetPos)
        {
            StopMove();
            StopLanding();
            moveRoutine = StartCoroutine(MoveCoroutine(targetPos));
        }

        // Süper eşleşme: taş, korunan taşa doğru sabit hızla kayar. Konum yerine
        // taşın kendisi izlenir; o sırada bir hücre inerse buluşma noktası da iner.
        public void MergeInto(Transform target, float duration)
        {
            StopMove();
            StopLanding();
            SetGemOrder(SlidingOrder);
            moveRoutine = StartCoroutine(MergeCoroutine(target, duration));
        }

        // Taşlar tam üst üste binmeden, yolun bu kadarında özel taş doğar.
        private const float MergeReach = 0.8f;

        // Kayan taş, yerinde duran ve düşen taşların önünden geçer. Havuza dönünce sıfırlanır.
        private const int SlidingOrder = 1;

        private void SetGemOrder(int order)
        {
            if (potionVisual != null) potionVisual.sortingOrder = order;
        }

        // Birleşme kilidi. Havuza dönen taşta kendiliğinden kalkar.
        public void SetMerging(bool merging) => IsMerging = merging;

        // Eşleşmede korunan ya da ışık topunun çarptığı taş özel taşa dönüşür.
        // vertical yalnızca rokette anlamlıdır: dikey roket sütunu, yatay roket satırı temizler.
        public void BecomeSpecial(PotionType type, bool vertical = false)
        {
            potionType = type;
            IsVerticalRocket = type == PotionType.Rocket && vertical;

            ReturnModels();
            HideGem();

            switch (type)
            {
                case PotionType.Bomb: Model<BombModel>(); break;
                case PotionType.Rocket: Model<RocketModel>().SetVertical(vertical); break;
                case PotionType.Propeller: Model<PropellerModel>(); break;
                case PotionType.LightBall: Model<LightBallModel>(); break;
            }
        }

        public void UseModels(SpecialModelPool pool) => modelPool = pool;

        // Taşın gösterdiği T modeli; yoksa havuzdan alınıp açılır.
        private T Model<T>() where T : SpecialModel
        {
            foreach (SpecialModel shown in models)
            {
                if (shown is T ready) return ready;
            }

            T model = modelPool.Take<T>(transform);
            model.gameObject.SetActive(true);
            models.Add(model);

            return model;
        }

        private void ReturnModels()
        {
            foreach (SpecialModel model in models) model.gameObject.SetActive(false);

            models.Clear();
        }

        // Özel modelin arkasından taşın rengi ya da seçim çerçevesi sızmasın;
        // ClearSpecial geri açar.
        private void HideGem()
        {
            if (potionVisual != null) potionVisual.enabled = false;
            if (selectedVisual != null) selectedVisual.SetActive(false);
        }

        // Yeni özel taşın oluşma gösterisi.
        public void PlayAppear() => models[0].Appear();

        // Süper bomba: iki bomba tek ve büyük bir bomba olur, fitili bu sürede yanar.
        public void IgniteSuperBomb(float duration) => Model<BombModel>().Ignite(duration, swell: true);

        // Çift roket: bu taş ikizini de çizer, ikisi bu sürede birbirinin çevresinde döner.
        public void MergeRockets(float duration) => Model<RocketModel>().Merge(duration);

        // Roket + bomba: hangisi olursa olsun bu taş ikisini de çizer.
        public void LoadVolley(float duration)
        {
            Model<BombModel>().Load(duration);
            Model<RocketModel>().Load(duration);
        }

        // Işık topu şimşek atmaya başlar; havuza dönene kadar döner.
        public void ChargeLightBall() => Model<LightBallModel>().Charge();

        // Havuza dönerken çağrılır.
        public void ClearSpecial()
        {
            potionType = originalPotionType;
            IsMerging = false;
            PoolVersion++;

            IsVerticalRocket = false;

            StopSwapSmoke();
            SetGemOrder(0);

            ReturnModels();

            if (potionVisual != null) potionVisual.enabled = true;
            if (selectedVisual != null) selectedVisual.SetActive(false);
        }

        // spacing: bir hücre. Altındaki düşen taşla (SetFallBelow) arasında hep bu kadar kalır.
        public void MoveToDown(Vector2 targetPos, float startDelay, float spacing)
        {
            fallTarget = ToLocal(targetPos);
            fallSpacing = spacing;

            if (isFalling) return;

            // Birleşirken gizlenmiş özel taş: coroutine çalışamaz, doğrudan yerine geçer.
            if (!isActiveAndEnabled)
            {
                transform.localPosition = fallTarget;
                return;
            }

            StopMove();
            StopLanding();
            isFalling = true;
            SettledAt = float.PositiveInfinity;
            moveRoutine = StartCoroutine(FallCoroutine(startDelay));
        }

        // Dünya konumunun tahtadaki yerel karşılığı; taşın derinliği korunur.
        private Vector3 ToLocal(Vector2 worldPosition) =>
            transform.parent.InverseTransformPoint(new Vector3(worldPosition.x, worldPosition.y, transform.position.z));

        // Aynı sütunda bir alttaki taş; ondan hızlı düşen taş içine girmez.
        public void SetFallBelow(Potion below)
        {
            if (isFalling) fallBelow = below;
        }

        // Taş hareket hâlindeyken yeni bir hedef alabiliyor (cascade sürerken yapılan
        // takas gibi). İki MoveCoroutine aynı anda transform'a yazar ve hangisi önce
        // biterse IsMoving'i temizler — bekleyen kod yanlış anda devam eder.
        // Bu yüzden yeni hareket başlamadan önce eskisi kesilir.
        private void StopMove()
        {
            if (moveRoutine != null)
            {
                StopCoroutine(moveRoutine);
                StopSwapSmoke();
            }

            if (isFalling) SettledAt = Time.time;

            moveRoutine = null;
            isMoving = false;
            isFalling = false;
            fallVelocity = 0f;
            fallBelow = null;
        }

        private void StopLanding()
        {
            if (landingRoutine != null)
            {
                StopCoroutine(landingRoutine);
                transform.localPosition = landingRest;
            }

            landingRoutine = null;
            SetShape(0f);
        }

        // Pozitif: uzun ve ince, negatif: basık ve geniş.
        private void SetShape(float stretch)
        {
            transform.localScale = new Vector3(
                baseScale.x * (1f - stretch * 0.8f),
                baseScale.y * (1f + stretch),
                baseScale.z);
        }

        // Havuza dönerken obje kapanır ve coroutine'ler durur; elde kalan referans
        // temizlenmezse taş yeniden kullanıldığında geçersiz bir handle taşır.
        private void OnDisable()
        {
            StopMove();
            StopLanding();
        }

        private IEnumerator MoveCoroutine(Vector2 targetPos)
        {
            isMoving = true;

            float elapsed = 0f;
            Vector3 startPos = transform.localPosition;
            Vector3 target = ToLocal(targetPos);

            StartSwapSmoke(target - startPos);

            while (elapsed < SwapDuration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / SwapDuration);

                transform.localPosition = Vector3.Lerp(startPos, target, t);

                DriveSwapSmoke(t);

                yield return null;
            }
            transform.localPosition = target;

            StopSwapSmoke();

            // Taş hedefine vardı: tahta mantığı buradan itibaren serbest.
            isMoving = false;
            moveRoutine = null;
        }

        private IEnumerator MergeCoroutine(Transform target, float duration)
        {
            isMoving = true;

            Vector3 start = transform.localPosition;

            for (float elapsed = 0f; elapsed < duration;)
            {
                yield return null;
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / duration);

                Vector3 end = new(target.localPosition.x, target.localPosition.y, start.z);
                transform.localPosition = Vector3.Lerp(start, end, t * MergeReach);
            }

            isMoving = false;
            moveRoutine = null;
        }

        // Taş fallSpeed ile bırakılır, yerçekimiyle hızlanır, hızlandıkça uzar ve
        // hücresine değince yaylanır. Yaylanma hareketi uzatmaz: taş değdiği anda
        // tahta mantığı serbesttir.
        private IEnumerator FallCoroutine(float startDelay)
        {
            isMoving = true;

            // Kareye yuvarlanır: WaitForSeconds her taşta bir kare fazla bekliyor, sütunun
            // ilk iki taşının arası diğerlerinden açık kalıyordu.
            float startAt = Time.time + startDelay - Time.deltaTime * 0.5f;

            while (Time.time < startAt) yield return null;

            fallVelocity = fallSpeed;

            while (transform.localPosition != fallTarget)
            {
                fallVelocity = Mathf.Min(maxFallSpeed, fallVelocity + fallGravity * Time.deltaTime);

                Vector3 next = Vector3.MoveTowards(transform.localPosition, fallTarget, fallVelocity * Time.deltaTime);

                if (IsFallingInto(fallBelow, next.y))
                {
                    // Zaten fazla yaklaşmışsa yukarı sıçramaz, alttaki uzaklaşana kadar bekler.
                    next.y = Mathf.Min(transform.localPosition.y, fallBelow.transform.localPosition.y + fallSpacing);
                    fallVelocity = Mathf.Min(fallVelocity, fallBelow.fallVelocity);
                }

                transform.localPosition = next;
                SetShape(airStretch * Impact(fallVelocity));

                if (next != fallTarget) yield return null;
            }

            float impact = Impact(fallVelocity);

            isMoving = false;
            isFalling = false;
            fallBelow = null;
            moveRoutine = null;
            SettledAt = Time.time;

            landingRest = transform.localPosition;
            landingRoutine = StartCoroutine(LandingCoroutine(impact));
        }

        private float Impact(float velocity) => Mathf.InverseLerp(fallSpeed, FullImpactSpeed, velocity);

        // Alttaki taş hâlâ düşüyor ve arada bir hücreden az mı kaldı?
        private bool IsFallingInto(Potion below, float y)
        {
            return below != null
                && below.isFalling
                && below.XIndex == XIndex
                && below.YIndex < YIndex
                && y < below.transform.localPosition.y + fallSpacing;
        }

        // Kısa bir basılma, ardından tek ve yumuşak bir kalkıp oturma. Zıplarken şekil
        // değişmez: basılma ile uzama art arda gelirse taş titriyor gibi görünür.
        private IEnumerator LandingCoroutine(float impact)
        {
            const float squashDuration = 0.034f;

            // Taş merkezinden ölçeklenir; alt kenarın yerinde kalması için bu kadar iner.
            const float halfHeight = 0.25f;

            float squash = landingSquash * impact;
            float bounce = landingBounce * impact;

            for (float elapsed = 0f; elapsed < squashDuration + landingDuration; elapsed += Time.deltaTime)
            {
                float press = squash * Mathf.Clamp01(1f - elapsed / squashDuration);
                float hop = Mathf.Clamp01((elapsed - squashDuration) / landingDuration);

                transform.localPosition = landingRest + Vector3.up * (4f * hop * (1f - hop) * bounce - press * halfHeight);
                SetShape(-press);

                yield return null;
            }

            transform.localPosition = landingRest;
            SetShape(0f);
            landingRoutine = null;
        }

        // Eşleşen taş şişmeden, çok kısa bir küçülmeyle kırılmaya hazırlanır.
        // Havuza dönerken OnDisable ölçeği baseScale'e sıfırlar.
        public IEnumerator ShrinkOut()
        {
            StopMove();
            StopLanding();

            for (float elapsed = 0f; elapsed < matchShrinkDuration;)
            {
                yield return null;
                elapsed += Time.deltaTime;

                transform.localScale = baseScale * Mathf.Lerp(1f, matchShrinkScale, elapsed / matchShrinkDuration);
            }
        }

        // Duman taşın ÇOCUĞU olduğu için normalde ona yapışık gider. Gecikme
        // hissi vermek adına dünya konumu her karede elle sürülüyor: hedefe
        // Lerp ile yaklaşır, yani taş hızlandıkça geride kalır.
        private void StartSwapSmoke(Vector2 direction)
        {
            // Yerinde duran taş (içine başka bir özel taş giren ışık topu) iz bırakmaz.
            if (swapSmoke == null || direction.sqrMagnitude < 0.0001f) return;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            swapSmokeRot = Quaternion.Euler(0f, 0f, angle);

            Transform smoke = swapSmoke.transform;

            smoke.localRotation = swapSmokeRot;
            smoke.localScale = swapSmokeHomeScale;
            smoke.position = SwapSmokeAnchor();

            swapSmoke.SetActive(true);
        }

        // Dumanın peşinden koştuğu nokta: taşın GİDİŞ YÖNÜNÜN TERSİNDE,
        // smokeTrail kadar geride. swapSmokeRot +x'i hareket yönüne çevirdiği
        // için "geri" yönü basitçe Vector3.left oluyor.
        private Vector3 SwapSmokeAnchor()
        {
            Vector3 behind = swapSmokeRot * (Vector3.left * smokeTrail);

            return transform.TransformPoint(swapSmokeHome + behind);
        }

        private void DriveSwapSmoke(float t)
        {
            if (swapSmoke == null) return;

            Transform smoke = swapSmoke.transform;

            smoke.position = Vector3.Lerp(smoke.position, SwapSmokeAnchor(), smokeFollow * Time.deltaTime);

            // Duman hareket yönüne döndürülmüş durumda, yani LOCAL x = gidiş ekseni.
            // x uzar, y aynı oranda incelir: yatay takasta dünyada x büyür/y küçülür,
            // dikey takasta obje 90° dönük olduğu için tam tersi olur.
            Vector3 stretched = new Vector3(swapSmokeHomeScale.x * smokeGrow,
                                            swapSmokeHomeScale.y / smokeGrow,
                                            swapSmokeHomeScale.z);

            smoke.localScale = Vector3.Lerp(swapSmokeHomeScale, stretched, t);
        }

        private void StopSwapSmoke()
        {
            if (swapSmoke == null) return;

            swapSmoke.SetActive(false);

            Transform smoke = swapSmoke.transform;

            smoke.localPosition = swapSmokeHome;
            smoke.localRotation = swapSmokeHomeRot;
            smoke.localScale = swapSmokeHomeScale;
        }

    }
}
