using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float jumpSpeed = 7f;
    [SerializeField] float groundPoundSpeed = 15f;
    [SerializeField] float diveSpeed = 5f;
    [SerializeField] float diveDuration = 0.25f;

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
    bool hasDived = false;
    bool isSprinting = false;

    float diveTimeLeft = 0f;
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
    }

    void Update()
    {
        if (diveTimeLeft > 0f)
        {
            diveTimeLeft -= Time.deltaTime;
        }

        CheckLanding();
        Run();
        FlipSprite();
        HandleParticle();
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (!isAlive || !canJump || !value.isPressed) { return; }

        if (!feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")))
        {
            return;
        }

        Jump();
    }

    void Run()
    {
        if (!isAlive) { return; }

        float currentSpeed = isSprinting ? moveSpeed * 1.5f : moveSpeed;
        float horizontalSpeed = 0f;

        if (canWalk)
        {
            horizontalSpeed = moveInput.x * currentSpeed;
        }

        if (diveTimeLeft > 0f)
        {
            horizontalSpeed += diveDirection * diveSpeed;
        }

        Vector2 playerVelocity = new Vector2(horizontalSpeed, myRigidBody.linearVelocity.y);
        myRigidBody.linearVelocity = playerVelocity;

        bool hasHorizontalSpeed = Mathf.Abs(horizontalSpeed) > Mathf.Epsilon;

        if (feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")))
        {
            myAnimator.SetBool("isRunning", canWalk && hasHorizontalSpeed);
        }
    }

    public void OnSprint(InputValue value)
    {
        if (!isAlive || !canWalk)
        {
            isSprinting = false;
            return;
        }

        isSprinting = value.isPressed;
    }

    public void OnGroundPound(InputValue value)
    {
        if (!isAlive || !canGroundPound || isGroundPounding || !value.isPressed)
        {
            return;
        }

        if (feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")))
        {
            return;
        }

        isGroundPounding = true;
        diveTimeLeft = 0f;

        myRigidBody.linearVelocity = new Vector2(0f, -groundPoundSpeed);
        myAnimator.SetBool("isRunning", false);
    }

    public void OnDive(InputValue value)
    {
        if (!isAlive || !canDive || hasDived || !value.isPressed)
        {
            return;
        }

        if (feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground")))
        {
            return;
        }

        hasDived = true;
        isGroundPounding = false;

        diveDirection = mySpriteRenderer.flipX ? -1f : 1f;
        diveTimeLeft = diveDuration;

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
        isGroundPounding = false;
        hasDived = false;
        isSprinting = false;
        diveTimeLeft = 0f;

        myAnimator.SetBool("isJumping", false);
        myAnimator.SetBool("isRunning", false);
        myAnimator.SetTrigger("Dying");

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
            isGroundPounding = false;
            hasDived = false;
            diveTimeLeft = 0f;

            myAnimator.SetBool("isJumping", false);
        }
    }

    void HandleParticle()
    {
        if (myParticles == null) { return; }

        bool isMoving = Mathf.Abs(myRigidBody.linearVelocity.x) >= 1f;
        bool isGrounded = feetCollider.IsTouchingLayers(LayerMask.GetMask("Ground"));

        if (isAlive && isGrounded && canWalk && isMoving)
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