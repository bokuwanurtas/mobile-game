using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.InputSystem;

public class Player2D : MonoBehaviour
{

    public GameObject portal;

    public PlayerStats stats;  
    private Rigidbody2D rb;

    private float jumpForce;    
    private bool onGround;
    private bool exiting;
    private bool falling;
    public bool IsExiting => exiting;

    private Animator anim;
    private SpriteRenderer sr;
    private PlayerInput playerInput;
    private InputAction moveAction;
    private InputAction jumpAction;

    // Coin
    private int coins;
    private int coinsTotal;
    public TextMeshProUGUI coinsText;

    public SurvivalTimer survivalTimer;

    public AudioClip pickupClip;
    public AudioClip jumpClip;
    AudioSource src;

    void Start()
    {
        coinsTotal = GameObject.FindGameObjectsWithTag("Coin").Length;
        jumpForce = LevelController.instance.level.jumpForce;

        if (portal != null){
            portal.SetActive(false);
        }

        onGround = true;
        anim.SetBool("Grounded", true);

        src = GetComponent<AudioSource>();
        UpdateCoinsText();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!enabled || exiting || falling) return;
        if (other.CompareTag("Coin"))
        {
            JuicePass.Burst(JuicePass.Moment.Pickup, other.transform.position);
            Destroy(other.gameObject);
            coins++;
            UpdateCoinsText();
            if (AudioManager.instance != null)
                AudioManager.instance.PlaySound(pickupClip);
        }

        
        if (other.CompareTag("Exit"))
        {
            if (coins < coinsTotal)
            {
                Debug.Log("Collect all coins first! " + coins + " / " + coinsTotal);
            }
            else if (survivalTimer != null && !survivalTimer.TimeCompleted)
            {
                Debug.Log("Survive " + survivalTimer.goal + " seconds first!");
            }
            else
            {
                exiting = true;
                StartCoroutine(ExitLevel());
            }
        }

    }

    IEnumerator ExitLevel()
    {
        JuicePass.Burst(JuicePass.Moment.Win, transform.position);
        rb.linearVelocity = Vector2.zero;
        var shooter = GetComponent<Shooter>(); if (shooter != null) shooter.enabled = false;
        LevelController.instance.CompleteLevel(coins * stats.coinPoints);
        yield return new WaitForSecondsRealtime(.65f);
        int nextLevel = SceneManager.GetActiveScene().buildIndex + 1;
        ReleaseAds.BetweenLevels(() => SceneManager.LoadScene(nextLevel));
    }

    // Jump and check onGround
    void Update()
    {
        if (exiting || falling || Time.timeScale == 0f) return;
        if (jumpAction.WasPressedThisFrame() && onGround)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            onGround = false;
            anim.SetBool("Grounded", false);

            if (AudioManager.instance != null)
                AudioManager.instance.PlaySound(jumpClip);
        }
        
        if (survivalTimer != null && portal != null)
        {
            if (coins >= coinsTotal && survivalTimer.TimeCompleted
                && !portal.activeSelf)
            {
                portal.SetActive(true);
                JuicePass.Burst(JuicePass.Moment.Win, portal.transform.position);
                Debug.Log("PORTAL OPENED!");
            }
        }
        CheckFall();
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        if (!enabled || exiting || falling) return;
        if (other.gameObject.CompareTag("Ground"))
        {
            for (int i = 0; i < other.contactCount; i++)
            {
                ContactPoint2D contact = other.GetContact(i);
                if (contact.normal.y < .5f) continue;
                if (!onGround) JuicePass.Burst(JuicePass.Moment.Landing, contact.point);
                onGround = true;
                anim.SetBool("Grounded", true);
                break;
            }
        }

        if (other.gameObject.CompareTag("Enemy"))
        {
            falling = true;
            GetComponent<Health>().ForceDeath();
        }
    }

    // Move to the left and right
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        playerInput = GetComponent<PlayerInput>();
        moveAction = playerInput.actions["Move"];
        jumpAction = playerInput.actions["Jump"];
    }

    void FixedUpdate()
    {
        if (!enabled || exiting || falling) return;
        if (rb.linearVelocity.y < -.2f) onGround = false;
        float x = moveAction.ReadValue<Vector2>().x;

        rb.linearVelocity = new Vector2(x * stats.speed, rb.linearVelocity.y);

        anim.SetBool("isRunning", x != 0);

        if (x != 0)
            sr.flipX = x < 0;
    }

    void UpdateCoinsText()
    {
        if (coinsText != null)
        {
            coinsText.text = coins + " / " + coinsTotal;
        }
    }

    void CheckFall()
    {
        if (transform.position.y < stats.fallLimitY)
        {
            falling = true;
            GetComponent<Health>().ForceDeath();
        }
    }
}
