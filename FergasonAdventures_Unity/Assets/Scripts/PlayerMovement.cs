using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float jumpSpeed = 7f;
    [SerializeField] float groundPoundSpeed = 15f;
    [SerializeField] float groundPoundStartup = 0.35f;
    [SerializeField] float diveSpeed = 5f;

    [Header("Allowed Moves")]
    [SerializeField] bool canWalk = true;
    [SerializeField] bool canJump = true;
    [SerializeField] bool canGroundPound = true;
    [SerializeField] bool canDive = true;

    [Header("Audio and Death")]
    [SerializeField] AudioClip deathSFX;
    [SerializeField] AudioClip jumpSFX;
    [SerializeField] Vector2 deathKick = new Vector2(0f, 5f);

    bool isAlive = true;
    bool isGroundPounding = false;
    bool isDiving = false;

    float gravityScaleAtStart;
    float groundPoundTimeLeft = 0f;
    float diveDirection = 1f;

    Vector2 moveInput;
    Rigidbody2D myRigidBody;
    Animator myAnimator;
    SpriteRenderer mySpriteRenderer;
    CircleCollider2D feetCollider;
    BoxCollider2D myBoxCollider;
    ParticleSystem myParticles;

    void Start()
    {
        myRigidBody = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
        mySpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        feetCollider = GetComponent<CircleCollider2D>();
        myBoxCollider = GetComponent<BoxCollider2D>();
        myParticles = GetComponent<ParticleSystem>();

        gravityScaleAtStart = myRigidBody.gravityScale;
    }

    void Update()
    {
        FlipSprite();
        HandleParticle();
    }

    void FixedUpdate()
    {
        CheckLanding();
        HandleGroundPound();
        Run();
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (!isAlive || !canJump || isDiving || isGroundPounding || !value.isPressed)
        {
            return;
        }

        if (!feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")))
        {
            return;
        }

        Jump();
    }

    void Run()
    {
        if (!isAlive) { return; }

        float horizontalSpeed = 0f;

        if (isDiving)
        {
            horizontalSpeed = diveDirection * diveSpeed;
        }
        else if (canWalk && !isGroundPounding)
        {
            horizontalSpeed = moveInput.x * moveSpeed;
        }

        Vector2 playerVelocity = new Vector2(horizontalSpeed, myRigidBody.linearVelocity.y);
        myRigidBody.linearVelocity = playerVelocity;

        bool hasHorizontalSpeed = Mathf.Abs(horizontalSpeed) > Mathf.Epsilon;

        if (feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")))
        {
            myAnimator.SetBool("isRunning", canWalk && !isDiving && !isGroundPounding && hasHorizontalSpeed);
        }
    }

    public void OnGroundPound(InputValue value)
    {
        if (!isAlive || !canGroundPound || isGroundPounding || isDiving || !value.isPressed)
        {
            return;
        }

        if (feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")))
        {
            return;
        }

        isGroundPounding = true;
        groundPoundTimeLeft = groundPoundStartup;

        myRigidBody.gravityScale = 0f;
        myRigidBody.linearVelocity = Vector2.zero;

        myAnimator.SetBool("isRunning", false);

        if (groundPoundTimeLeft <= 0f)
        {
            myRigidBody.gravityScale = gravityScaleAtStart;
            myRigidBody.linearVelocity = new Vector2(0f, -groundPoundSpeed);
        }
    }

    void HandleGroundPound()
    {
        if (!isAlive || !isGroundPounding) { return; }

        if (groundPoundTimeLeft > 0f)
        {
            groundPoundTimeLeft -= Time.fixedDeltaTime;

            myRigidBody.linearVelocity = Vector2.zero;

            if (groundPoundTimeLeft <= 0f)
            {
                groundPoundTimeLeft = 0f;

                myRigidBody.gravityScale = gravityScaleAtStart;
                myRigidBody.linearVelocity = new Vector2(0f, -groundPoundSpeed);
            }
        }
    }

    void StopGroundPound()
    {
        if (!isGroundPounding) { return; }

        isGroundPounding = false;
        groundPoundTimeLeft = 0f;

        myRigidBody.gravityScale = gravityScaleAtStart;
    }

    public void OnDive(InputValue value)
    {
        if (!isAlive || !canDive || isDiving || !value.isPressed)
        {
            return;
        }

        if (feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")))
        {
            return;
        }

        StopGroundPound();

        isDiving = true;
        diveDirection = mySpriteRenderer.flipX ? -1f : 1f;

        myRigidBody.linearVelocity = new Vector2(diveDirection * diveSpeed, jumpSpeed * 0.5f);
        myAnimator.SetBool("isRunning", false);
    }

    void Jump()
    {
        Vector2 jumpVelocity = new Vector2(myRigidBody.linearVelocity.x, jumpSpeed);
        myRigidBody.linearVelocity = jumpVelocity;

        AudioSource.PlayClipAtPoint(jumpSFX, myBoxCollider.transform.position);
        myAnimator.SetBool("isJumping", true);

        if (myParticles != null)
        {
            myParticles.Stop();
        }
    }

    void FlipSprite()
    {
        if (isDiving || isGroundPounding) { return; }

        if (Mathf.Abs(myRigidBody.linearVelocity.x) > Mathf.Epsilon)
        {
            mySpriteRenderer.flipX = myRigidBody.linearVelocity.x < 0f;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Enemy") ||
            collision.collider.CompareTag("Hazard"))
        {
            KillPlayer();
        }
    }

    public void KillPlayer()
    {
        if (!isAlive) { return; }

        isAlive = false;
        isDiving = false;

        StopGroundPound();

        myAnimator.SetBool("isJumping", false);
        myAnimator.SetBool("isRunning", false);
        myAnimator.SetTrigger("Dying");

        GetComponent<SpriteRenderer>().flipY = true;

        AudioSource.PlayClipAtPoint(deathSFX, myBoxCollider.transform.position);

        myRigidBody.linearVelocity = deathKick;
        myBoxCollider.enabled = false;
        feetCollider.enabled = false;

        if (myParticles != null)
        {
            myParticles.Stop();
        }

        FindAnyObjectByType<GameSession>().ProcessPlayerDeath();
    }

    void CheckLanding()
    {
        if (!isAlive) { return; }

        if (feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")) &&
            myRigidBody.linearVelocity.y <= 0f)
        {
            StopGroundPound();

            isDiving = false;

            myAnimator.SetBool("isJumping", false);
        }
    }

    void HandleParticle()
    {
        if (myParticles == null) { return; }

        bool isMoving = Mathf.Abs(myRigidBody.linearVelocity.x) >= 1f;
        bool isGrounded = feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground"));

        if (isAlive && isGrounded && canWalk && !isDiving && !isGroundPounding && isMoving)
        {
            if (!myParticles.isPlaying)
            {
                myParticles.Play();
            }
        }
        else
        {
            if (myParticles.isPlaying)
            {
                myParticles.Stop();
            }
        }
    }
}