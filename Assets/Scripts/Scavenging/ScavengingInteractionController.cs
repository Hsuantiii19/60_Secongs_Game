using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchUp
{
    public sealed class ScavengingInteractionController : MonoBehaviour
    {
        private const float ReachSquared = ScavengingRules.InteractionDistance * ScavengingRules.InteractionDistance;
        private GameManager game;
        private GameSessionData session;
        private PlayerController player;
        private Camera view;
        private InventoryUI ui;
        private ItemSpawnManager spawns;
        private ContainerInteractable opening;
        private ContainerInteractable opened;
        private Vector2 openingPosition;
        private float openedFor;

        internal void Initialize(GameManager manager, PlayerController character, Camera camera,
            InventoryUI inventory, ItemSpawnManager spawnManager)
        {
            game = manager;
            session = game.Session;
            player = character;
            view = camera;
            ui = inventory;
            spawns = spawnManager;
            ui.CloseRequested += CloseContainer;
            game.PauseChanged += OnPauseChanged;
            ui.RefreshBag(session, Drop);
        }

        private bool CanInteract => game != null && game.State == GameState.Scavenging &&
            !game.IsPaused && Time.timeScale > 0f && ReferenceEquals(game.Session, session);

        private void Update()
        {
#if UNITY_EDITOR || DEBUG
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame && CanInteract)
                Reroll();
#endif
            if (!CanInteract)
            {
                ClearInteraction();
                return;
            }

            UpdateContainer();
            Mouse mouse = Mouse.current;
            Vector2 screen = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool pointerInWorld = mouse != null && view.pixelRect.Contains(screen) && !ui.BlocksWorld(screen);
            Vector2 pointer = view.ScreenToWorldPoint(screen);
            ItemPickup selected = null;
            ItemPickup nearest = null;
            float nearestDistance = ReachSquared;
            foreach (ItemPickup pickup in spawns.Ground)
            {
                float distance = ((Vector2)player.transform.position - pickup.Position).sqrMagnitude;
                bool reachable = distance <= ReachSquared;
                pickup.Highlight(reachable);
                if (!reachable)
                    continue;
                if (pointerInWorld && pickup.Contains(pointer))
                    selected = pickup;
                if (distance <= nearestDistance)
                {
                    nearest = pickup;
                    nearestDistance = distance;
                }
            }

            ItemPickup shown = selected != null ? selected : nearest;
            bool showDetails = shown != null && opened == null && opening == null;
            ui.ShowTooltip(showDetails ? shown.Item : null,
                showDetails ? (Vector2)view.WorldToScreenPoint(shown.Position) : Vector2.zero);
            if (!pointerInWorld || !mouse.leftButton.wasPressedThisFrame)
                return;

            if (selected != null)
            {
                if (Take(selected.Item, view.WorldToScreenPoint(selected.Position)))
                    spawns.Remove(selected);
                return;
            }

            foreach (ContainerInteractable container in spawns.Containers)
            {
                if (!container.Contains(pointer) || !WithinReach(container.Anchor))
                    continue;

                if (opening == null && opened != container && PlayerController.ReadDirection() == Vector2.zero)
                {
                    CloseContainer();
                    opening = container;
                    openingPosition = player.transform.position;
                    openedFor = 0f;
                    ui.ShowProgress(true, view.WorldToScreenPoint(player.transform.position));
                }
                break;
            }
        }

        private void UpdateContainer()
        {
            if (opened != null && !WithinReach(opened.Anchor))
                CloseContainer();
            if (opening == null)
                return;

            if (PlayerController.ReadDirection() != Vector2.zero ||
                ((Vector2)player.transform.position - openingPosition).sqrMagnitude > 0.0001f)
            {
                CancelOpening();
                return;
            }

            openedFor += Time.deltaTime;
            if (openedFor >= ScavengingRules.ContainerOpenSeconds)
            {
                opened = opening;
                AudioManager.Instance.PlaySfx(IsColdStorage(opened) ? AudioKeys.FridgeOpen : AudioKeys.DrawerOpen);
                CancelOpening();
                ui.ShowContainer(opened, TakeFromContainer);
                return;
            }

            ui.ShowProgress(true, view.WorldToScreenPoint(player.transform.position), openedFor);
        }

        private void TakeFromContainer(ItemDefinition item, Vector2 screen)
        {
            if (!CanInteract || opened == null || !WithinReach(opened.Anchor) || !opened.Contents.Contains(item))
                return;

            if (Take(item, screen))
            {
                opened.Contents.Remove(item);
                ui.ShowContainer(opened, TakeFromContainer);
            }
        }

        private bool Take(ItemDefinition item, Vector2 screen)
        {
            if (!CanInteract)
                return false;

            int firstSlot = session.UsedSlots;
            if (firstSlot + item.Slots > GameSessionData.BagCapacity)
            {
                ui.ReportFull();
                return false;
            }

            if (!session.TryAddItem(item))
                return false;

            ui.RefreshBag(session, Drop);
            ui.Fly(item, screen, firstSlot);
            AudioManager.Instance.PlaySfx(AudioKeys.Pickup);
            return true;
        }

        private void Drop(ItemDefinition expected)
        {
            if (!CanInteract || !session.TryRemoveItem(expected.Id, out ItemDefinition item))
                return;

            spawns.Drop(item, player.transform.position);
            ui.RefreshBag(session, Drop);
        }

        private bool WithinReach(Vector2 anchor) =>
            ((Vector2)player.transform.position - anchor).sqrMagnitude <= ReachSquared;

        internal bool DismissContainer()
        {
            if (opening == null && opened == null)
                return false;
            CancelOpening();
            CloseContainer();
            return true;
        }

        private void CloseContainer()
        {
            if (opened == null)
                return;

            string sound = IsColdStorage(opened) ? AudioKeys.FridgeClose : AudioKeys.DrawerClose;
            opened = null;
            AudioManager.Instance.PlaySfx(sound);
            ui.HideContainer();
        }

        private static bool IsColdStorage(ContainerInteractable container) =>
            container.Point.Id == "kitchen_fridge" || container.Point.Id == "dining_snack_cabinet";

        private void CancelOpening()
        {
            opening = null;
            ui.ShowProgress(false, Vector2.zero);
        }

        private void OnPauseChanged(bool paused)
        {
            if (paused)
                ClearInteraction();
        }

        private void ClearInteraction()
        {
            if (opened != null)
                CloseContainer();
            if (opening != null)
                CancelOpening();
            ui.ShowTooltip(null, Vector2.zero);
            foreach (ItemPickup pickup in spawns.Ground)
                pickup.Highlight(false);
        }

#if UNITY_EDITOR || DEBUG
        private void Reroll()
        {
            ClearInteraction();
            ui.ResetFeedback();
            while (session.Bag.Count > 0 && session.TryRemoveItem(session.Bag[0].Id, out _))
            {
            }

            spawns.Reroll();
            ui.RefreshBag(session, Drop);
        }
#endif

        private void OnDestroy()
        {
            if (game != null)
                game.PauseChanged -= OnPauseChanged;
            if (ui != null)
                ui.CloseRequested -= CloseContainer;
        }
    }
}
