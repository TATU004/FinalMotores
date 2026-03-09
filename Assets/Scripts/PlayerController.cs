using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement; // Necesario para reiniciar el nivel

public class PlayerController : MonoBehaviour
{
    [Header("Attributes")]
    [SerializeField] private float health = 100.0f;
    private bool isDead = false;

    [Header("Basic Movement")]
    [SerializeField] private float moveSpeed = 5.0f;

    [Header("Sprint")]
    [SerializeField] private float sprintSpeed = 10.0f;
    private bool isSprinting = false;

    [Header("Crouch")]
    [SerializeField] private float crouchSpeed = 3.0f;
    [SerializeField] private float crouchHeight = 0.9f;
    private bool isCrouching = false;

    [Header("Jump")]
    [SerializeField] private float jumpPower = 5.0f;

    [Header("Camera")]
    [SerializeField] private float mouseSensitivity = 200.0f;
    [SerializeField] private GameObject crosshair;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private CameraController cameraController;

    [Header("Player Property")]
    [SerializeField] private float gravity = 9.81f;
    [SerializeField] private float height = 1.8f;

    [Header("UI Panels")]
    [SerializeField] private GameObject damageOverlay;
    [SerializeField] private GameObject gameOverOverlay;
    [SerializeField] private GameObject victoryOverlay; // Nuevo panel de victoria

    public WeaponController weaponController;

    // Components
    private CharacterController controller;

    // Input Actions
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction crouchAction;
    private InputAction sprintAction;

    // Private attributes
    private float rotateX = 0.0f;
    private Vector3 velocity = Vector3.zero;

    // Events.
    public static event Action<float> OnHealthChanged;

    void Awake()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        lookAction = InputSystem.actions.FindAction("Look");

        jumpAction = InputSystem.actions.FindAction("Jump");
        jumpAction.performed += OnJump;

        crouchAction = InputSystem.actions.FindAction("Crouch");
        crouchAction.performed += OnCrouch;

        sprintAction = InputSystem.actions.FindAction("Sprint");
        sprintAction.started += OnSprintStart;
        sprintAction.canceled += OnSprintCancel;
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // SOLUCIÓN AL GAME OVER: Apagamos todos los paneles al empezar
        if (gameOverOverlay != null) gameOverOverlay.SetActive(false);
        if (damageOverlay != null) damageOverlay.SetActive(false);
        if (victoryOverlay != null) victoryOverlay.SetActive(false);
    }

    void Update()
    {
        if (isDead) return;

        controller.height = isCrouching ? crouchHeight : height;
        cameraController.SetSprinting(isSprinting);
        crosshair.SetActive(!isSprinting);

        float currentSpeed = isSprinting ? sprintSpeed : isCrouching ? crouchSpeed : moveSpeed;
        Vector2 moveValue = moveAction.ReadValue<Vector2>().normalized;

        velocity.x = moveValue.x * currentSpeed;
        velocity.z = moveValue.y * currentSpeed;

        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        velocity.y -= gravity * Time.deltaTime;

        Vector3 motion = (
            transform.forward * velocity.z +
            transform.right * velocity.x +
            transform.up * velocity.y
        ) * Time.deltaTime;

        controller.Move(motion);
        HandleLook();
    }

    private void HandleLook()
    {
        Vector2 lookValue = lookAction.ReadValue<Vector2>();

        float mouseX = lookValue.x * mouseSensitivity * Time.deltaTime;
        transform.Rotate(Vector3.up * mouseX);

        float mouseY = lookValue.y * mouseSensitivity * Time.deltaTime;
        rotateX -= mouseY;
        rotateX = Mathf.Clamp(rotateX, -90.0f, 90.0f);
        cameraTransform.localRotation = Quaternion.Euler(rotateX, 0, 0);
    }

    public void TakeDamage(float damageAmount)
    {
        if (isDead) return;

        health -= damageAmount;
        OnHealthChanged?.Invoke(health);

        damageOverlay.SetActive(true);
        StartCoroutine(HideDamageOverlay());

        if (health <= 0)
        {
            Die();
        }
    }

    public void AddHealth(float amount)
    {
        if (isDead) return;
        health += amount;
        OnHealthChanged?.Invoke(health);
    }

    private void Die()
    {
        isDead = true;
        gameOverOverlay.SetActive(true);
        UnlockCursor();
    }

    // --- NUEVA LÓGICA DE VICTORIA ---
    public void EnemyKilled()
    {
        // Busca todos los objetos con el Tag "Enemy"
        GameObject[] Zombie = GameObject.FindGameObjectsWithTag("Enemy");

        // Si queda 1 o menos (el que se acaba de morir), ganamos
        if (Zombie.Length <= 1)
        {
            WinGame();
        }
    }

    private void WinGame()
    {
        isDead = true; // Detenemos al jugador
        victoryOverlay.SetActive(true); // Mostramos el panel de victoria
        UnlockCursor();
    }

    // Función para el botón de "Volver a jugar"
    public void RestartGame()
    {
        // Recarga la escena actual
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void UnlockCursor()
    {
        // Libera el mouse para poder hacer click en los botones
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    IEnumerator HideDamageOverlay()
    {
        yield return new WaitForSeconds(1.0f);
        if (damageOverlay != null)
            damageOverlay.SetActive(false);
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        if (!isDead && controller.isGrounded)
            velocity.y = jumpPower;
    }

    private void OnCrouch(InputAction.CallbackContext context) => isCrouching = !isCrouching;
    private void OnSprintStart(InputAction.CallbackContext context) => isSprinting = true;
    private void OnSprintCancel(InputAction.CallbackContext context) => isSprinting = false;

    private void OnDestroy()
    {
        jumpAction.performed -= OnJump;
        crouchAction.performed -= OnCrouch;
        sprintAction.started -= OnSprintStart;
        sprintAction.canceled -= OnSprintCancel;
    }
}