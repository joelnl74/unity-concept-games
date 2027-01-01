using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Turns keys and sticks into the command of your mage. Presses wait in line and go in the order you made
    /// them, so typing faster than the fight steps never loses or swaps an element.
    /// </summary>
    public sealed class LocalMageInput : MonoBehaviour
    {
        private const int LongestQueue = 8;
        private const float StickAimMetres = 7f;
        private const float StickDeadZone = 0.3f;

        [SerializeField] private InputActionAsset controls;
        [SerializeField] private Camera view;

        private readonly Queue<Press> presses = new Queue<Press>(LongestQueue);
        private InputActionMap map;
        private InputAction move;
        private InputAction aimStick;
        private InputAction pointer;
        private Vector2 lastPointer;
        private Vector2 stickDirection = Vector2.up;
        private bool isAimingWithStick;

        /// <summary>The key to start the swarm was pressed.</summary>
        public event Action StartRequested;

        private enum Press
        {
            Fire,
            Water,
            Storm,
            Earth,
            CastForward,
            CastAround,
            Dodge,
            PointOut
        }

        private void Awake()
        {
            map = controls.FindActionMap("Mage", true);
            move = map.FindAction("Move", true);
            aimStick = map.FindAction("AimStick", true);
            pointer = map.FindAction("Pointer", true);
        }

        private void OnEnable()
        {
            map.actionTriggered += OnAction;
            map.Enable();
        }

        private void OnDisable()
        {
            map.actionTriggered -= OnAction;
            map.Disable();
        }

        /// <summary>The command for the next step of the fight. Takes one press out of the line.</summary>
        public MageCommand NextCommand(Mage mage)
        {
            var command = new MageCommand { Move = move.ReadValue<Vector2>(), AimPoint = FindAimPoint(mage.Position) };
            if (presses.Count == 0)
            {
                return command;
            }
            bool isCast = presses.Peek() == Press.CastForward || presses.Peek() == Press.CastAround;
            if (isCast && !mage.IsDown && !mage.CanCast)
            {
                return command;
            }
            Fill(ref command, presses.Dequeue());
            return command;
        }

        private static void Fill(ref MageCommand command, Press press)
        {
            switch (press)
            {
                case Press.CastForward:
                    command.CastForward = true;
                    break;
                case Press.CastAround:
                    command.CastAround = true;
                    break;
                case Press.Dodge:
                    command.Dodge = true;
                    break;
                case Press.PointOut:
                    command.PointOut = true;
                    break;
                default:
                    command.Rune = (Element)press;
                    break;
            }
        }

        private void OnAction(InputAction.CallbackContext context)
        {
            if (!context.performed || ConceptRuntime.Paused)
            {
                return;
            }
            if (context.action.name == "Start")
            {
                StartRequested?.Invoke();
                return;
            }
            if (presses.Count < LongestQueue && Enum.TryParse(context.action.name, out Press press))
            {
                presses.Enqueue(press);
            }
        }

        private Vector2 FindAimPoint(Vector2 from)
        {
            Vector2 stick = aimStick.ReadValue<Vector2>();
            Vector2 pointed = pointer.ReadValue<Vector2>();
            if (stick.magnitude > StickDeadZone)
            {
                stickDirection = stick.normalized;
                isAimingWithStick = true;
            }
            else if (pointed != lastPointer)
            {
                isAimingWithStick = false;
            }
            lastPointer = pointed;
            return isAimingWithStick ? from + stickDirection * StickAimMetres : (Vector2)view.ScreenToWorldPoint(pointed);
        }
    }
}
