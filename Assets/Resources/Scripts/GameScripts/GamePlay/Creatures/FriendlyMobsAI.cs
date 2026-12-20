using System.Collections;
using UnityEngine;
using TMPro;

//Поведінка істот, що не нападають

public class FriendlyMobsAI : MonoBehaviour, IHittable
{
    [Header("UI")]
    public GameObject hpUI;
    public TextMeshProUGUI hpText;

    public float patrolRadius = 4f;
    public float patrolSpeed = 1f;
    public float fleeSpeed = 4f;
    public float fleeDuration = 5f;
    public float hitDuration = 0.5f;
    public float showHpDistance = 3f;

    private enum State { Patrol, Hit, Flee, Dead }
    private State state = State.Patrol;

    private Rigidbody2D rb;
    private Animator anim;
    private Transform player;
    private Vector2 startPosition, patrolTarget;
    private bool isWaiting;
    private float waitTime, hitTimer, fleeTimer;

    public int health = 10;
    [Header("Drop on death")]
    public DropEntry[] deathDrops;

    private Vector2 fleeDir;
    private float fleeRepathTimer;

    public ParticleSystem deathVfx;

    //Підсвічення червоним, коли отримав урон
    private SpriteRenderer sprite;
    private Color baseColor;
    private Coroutine flashRoutine;

    //Пасивний дроп ресурсу 
    [Header("Periodic drop")]
    public bool isDropping;
    [ShowIf("isDropping")] public CollectableType periodicDropItem;
    [ShowIf("isDropping")] public float dropIntervalMinutes = 24f;

    private float dropTimer;

    void Start()
    {
        dropTimer = dropIntervalMinutes * 60f;
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) baseColor = sprite.color;
        if (hpText != null) hpText.text = health.ToString();
        if (hpUI != null) hpUI.SetActive(false);
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        startPosition = transform.position;
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        ChooseNewPatrolPoint();
    }

    void Update()
    {
        if (hpUI != null && state != State.Dead && player != null)
        {
            bool near = Vector2.Distance(transform.position, player.position) <= showHpDistance;
            if (hpUI.activeSelf != near) hpUI.SetActive(near);
        }
        if (isDropping && state != State.Dead)
        {
            dropTimer -= Time.deltaTime;
            if (dropTimer <= 0f)
            {
                dropTimer = dropIntervalMinutes * 60f;
                DropPeriodicItem();
            }
        }
        switch (state)
        {
            case State.Patrol:
                Patrol();
                break;

            case State.Hit:
                Move(Vector2.zero);
                hitTimer -= Time.deltaTime;
                if (hitTimer <= 0f)
                {
                    fleeRepathTimer = 0f;
                    state = State.Flee;
                    fleeTimer = fleeDuration;
                    anim.SetBool("IsAggroMove", true);
                }
                break;

            case State.Flee:
                fleeTimer -= Time.deltaTime;
                Flee();
                if (fleeTimer <= 0f)
                {
                    if (hpUI != null) hpUI.SetActive(false);
                    state = State.Patrol;
                    isWaiting = false;
                    anim.SetBool("IsAggroMove", false);
                    ChooseNewPatrolPoint();
                }
                break;
        }
    }

    //Пасивний дроп предметів (опціонально)
    void DropPeriodicItem()
    {
        if (periodicDropItem == CollectableType.NONE) return;
        Collectable prefab = ItemManager.Instance.GetItemByType(periodicDropItem);
        if (prefab == null) return;

        Transform parent = GameObject.Find("Collectables")?.transform;
        Vector3 offset = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.5f, -0.2f), 0f);
        Instantiate(prefab, transform.position + offset, Quaternion.identity, parent);
    }

    //Поведінка моба при отримані урону
    public bool OnHit(int damage)
    {
        if (state == State.Hit || state == State.Dead) return false;

        health -= damage;
        Flash();
        if (hpText != null) hpText.text = Mathf.Max(0, health).ToString();
        if (hpUI != null) hpUI.SetActive(true);
        if (health <= 0)
        {
            Die();
            return true;
        }

        state = State.Hit;
        hitTimer = hitDuration;
        isWaiting = false;
        Move(Vector2.zero);
        anim.SetBool("IsMoving", false);
        anim.SetTrigger("isHit");
        return true;
    }

    //Підсвічування червоним при отримані урону
    IEnumerator HitFlash()
    {
        sprite.color = new Color(1f, 0.6f, 0.6f, baseColor.a);
        yield return new WaitForSeconds(hitDuration);
        sprite.color = baseColor;
        flashRoutine = null;
    }
    void Flash()
    {
        if (sprite == null) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(HitFlash());
    }
    void Move(Vector2 targetVelocity)
    {
        // 0.15 = наскільки сильно «затискає» руху назад до своєї швидкості (менше = легше штовхнути)
        rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, targetVelocity, 0.15f);
    }

    //Режим ходьби у стані спокою
    void Patrol()
    {
        if (!isWaiting)
        {
            MoveTo(patrolTarget, patrolSpeed);
            if (Vector2.Distance(transform.position, patrolTarget) < 0.3f)
            {
                isWaiting = true;
                waitTime = Random.Range(2f, 3f);
                Move(Vector2.zero);
                anim.SetBool("IsMoving", false);
            }
        }
        else
        {
            waitTime -= Time.deltaTime;
            if (waitTime <= 0f) { isWaiting = false; ChooseNewPatrolPoint(); }
        }
    }
    void ChooseNewPatrolPoint()
    {
        patrolTarget = startPosition + Random.insideUnitCircle * patrolRadius;
    }

    //Пришвидшене пересування після отримання урону
    void Flee()
    {
        fleeRepathTimer -= Time.deltaTime;
        if (fleeRepathTimer <= 0f)
        {
            fleeRepathTimer = 0.75f; // новий напрямок раз на 0.75 с
            Vector2 pos = transform.position;
            Vector2 away = player != null ? pos - (Vector2)player.position : Random.insideUnitCircle;
            // трохи випадковості, щоб не бігла строго по прямій
            away += Random.insideUnitCircle * 0.3f;
            fleeDir = away.normalized;

            Vector2 toHome = startPosition - pos;
            if (toHome.magnitude > patrolRadius * 1.5f)
                fleeDir = (fleeDir + toHome.normalized * 1.5f).normalized;

            SetAnimDirection(fleeDir);
        }

        Move(fleeDir * fleeSpeed);
        anim.SetBool("IsMoving", true);
    }

    void MoveTo(Vector2 target, float speed)
    {
        Vector2 dir = (target - (Vector2)transform.position).normalized;
        Move(dir * speed);
        SetAnimDirection(dir);
        anim.SetBool("IsMoving", true);
    }

    //Відмальовування в редакторі радіусу патрулювання та тікання
    void OnDrawGizmos()
    {
        Vector2 c = Application.isPlaying ? startPosition : (Vector2)transform.position;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(c, patrolRadius);          // зона патруля

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(c, patrolRadius * 1.5f);   // де починає тягнути додому під час втечі
    }

    //Поведінка моба після закінчення хп
    void Die()
    {
        if (hpUI != null) hpUI.SetActive(false);
        state = State.Dead;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        GetComponent<Collider2D>().enabled = false;
        anim.SetBool("IsMoving", false);
        anim.SetBool("isDead", true);
        if (deathVfx != null) deathVfx.Play();

        if (deathDrops != null)
        {
            Transform parent = GameObject.Find("Collectables")?.transform;
            foreach (DropEntry entry in deathDrops)
            {
                if (entry.item == CollectableType.NONE) continue;
                if (Random.Range(0f, 100f) > entry.chance) continue;

                Collectable prefab = ItemManager.Instance.GetItemByType(entry.item);
                if (prefab == null) continue;

                int amount = Random.Range(entry.minAmount, entry.maxAmount + 1);
                for (int i = 0; i < amount; i++)
                {
                    Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.2f), 0f);
                    Instantiate(prefab, transform.position + offset, Quaternion.identity, parent);
                }
            }
        }

        float deathLength = 1f; // запасне значення
        foreach (var clip in anim.runtimeAnimatorController.animationClips)
            if (clip.name == "Die") deathLength = clip.length; // ім'я має збігатися з назвою кліпу

        Destroy(gameObject, deathLength);
    }


    //Визначає значення по якій осі більше, щоб не багались анімації
    void SetAnimDirection(Vector2 dir)
    {
        float curX = anim.GetFloat("MoveX");
        bool horizontalNow = curX != 0f;

        // переключаємо вісь лише якщо інша вісь помітно переважає (на 25%)
        bool horizontal = horizontalNow
            ? Mathf.Abs(dir.x) * 1.25f > Mathf.Abs(dir.y)
            : Mathf.Abs(dir.x) > Mathf.Abs(dir.y) * 1.25f;

        anim.SetFloat("MoveX", horizontal ? Mathf.Sign(dir.x) : 0f);
        anim.SetFloat("MoveY", horizontal ? 0f : Mathf.Sign(dir.y));
    }
}