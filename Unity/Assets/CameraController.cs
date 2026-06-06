using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class CameraController : MonoBehaviour
{
    [Header("Velocità del movimento e Gravità")]
    [SerializeField] private float moveSpeed    = 4f;
    [SerializeField] private float gravity      = -9.81f;
    
    [Header("Salto")]
    [SerializeField] private float jumpForce    = 5f;         
    [SerializeField] private float groundCheckDistance = 0.2f;

    [Header("Look")]
    [SerializeField] private float lookSpeedX   = 0.5f;
    [SerializeField] private float lookSpeedY   = 0.5f;
    [SerializeField] private float pitchMin     = -80f;
    [SerializeField] private float pitchMax     = 80f;

    [Header("Raycast per le luci")]
    [Tooltip("seleziona in Inspector solo il layer Light")]
    [SerializeField] private LayerMask lightLayerMask;
    [SerializeField] private float rayDistance = 50f; 

    private CameraControls controls;
    private CharacterController controller;
    private Vector2 moveInput;
    private Vector2 lookInput;
    private float yaw;
    private float pitch;
    private float verticalVelocity;
    private bool  isGrounded;
    private bool jumpRequested = false;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        // inizializzo il sistema di input
        controls = new CameraControls();

        // movimento WASD
        controls.Camera.Move.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
        controls.Camera.Move.canceled  += ctx => moveInput = Vector2.zero;

        // rotazione col mouse (Mouse Look)
        controls.Camera.Look.performed += ctx => lookInput = ctx.ReadValue<Vector2>();
        controls.Camera.Look.canceled  += ctx => lookInput = Vector2.zero;
        
        controls.Camera.Jump.performed += ctx => jumpRequested = true;

        // toggle singola luce
        controls.Camera.ToggleLights.performed += ctx => ToggleSingleLight();

        

    }

    private void OnEnable()  => controls.Enable();
    private void OnDisable() => controls.Disable();

    private void Update()
    {
        HandleLook();
        HandleMovement();
    }

        private void HandleLook()
    {
        yaw   += lookInput.x * lookSpeedX;
        pitch -= lookInput.y * lookSpeedY;
        pitch  = Mathf.Clamp(pitch, pitchMin, pitchMax);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void HandleMovement()
    {
        // 1. controllo terra
        bool isGrounded = controller.isGrounded;
        if (isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // piccolo peso per tenere la camera a terra

        // 2. gestione salto
        if (jumpRequested && isGrounded)
            verticalVelocity = jumpForce;
        jumpRequested = false;  // reset richiesta

        // 3. movimento orizzontale in base all’input
        Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
        move *= moveSpeed;

        // 4. gravità e salto
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        // 5. applico lo spostamento con collisioni
        controller.Move(move * Time.deltaTime);
    }

    private void ToggleSingleLight()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("Nessuna Main Camera trovata!");
            return;
        }

        
    // —————————————
    // DIAGNOSTICA LAYERMASK
    int lightBit = 1 << LayerMask.NameToLayer("Light");
    Debug.Log($"lightLayerMask value = {lightLayerMask.value}, light bit = {lightBit}, masked? {(lightLayerMask.value & lightBit) != 0}");
    // —————————————


        // Debug: vedi il raggio in Scene View
        Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width/2f, Screen.height/2f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, rayDistance, lightLayerMask))
        {
            // Provo a prendere direttamente la Light sul collider
            Light light = hit.collider.GetComponent<Light>();
            if (light == null)
            {
                // Oppure la cerco tra i parent
                light = hit.collider.GetComponentInParent<Light>();
            }

            if (light != null)
            {
                light.enabled = !light.enabled;
                Debug.Log($"Toggled light '{light.name}' => {(light.enabled ? "ON" : "OFF")}");
            }
            else
            {
                Debug.Log("Nessuna Light sul GameObject colpito dal raycast.");
            }
        }
        else
        {
            Debug.Log("Nessuna luce sotto il centro dello schermo.");
        }
  
    }

}

