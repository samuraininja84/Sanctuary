using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif 

namespace Sanctuary
{
    public static class SaveProvider
    {
        private const string k_absoluteSaveProviderName = "SaveProvider [Absolute]";
        private const string k_globalSaveProviderName = "SaveProvider [Global]";

        /// <summary>
        /// A flag indicating whether to automatically save before the save provider is destroyed.
        /// </summary>
        public static bool saveOnExit = false;

        /// <summary>
        /// The absolute SaveProvider instance.
        /// </summary>
        private static ISaveController absolute;

        /// <summary>
        /// The global SaveProvider instance.
        /// </summary>
        private static ISaveController global;
        
        /// <summary>
        /// Retrieves the <see cref="AbsoluteSaveProvider"/>'s <see cref="SaveControllerBase"/> instance, creating one if it does not already exist.
        /// </summary>
        /// <remarks>
        /// This property checks for an existing <see cref="AbsoluteSaveProvider"/> instance. If none is found, it searches the scene for a <see cref="AbsoluteSaveProvider"/> component.
        /// If found, it bootstraps that instance. If no <see cref="AbsoluteSaveProvider"/> exists in the scene, a new GameObject is created with a <see cref="AbsoluteSaveProvider"/> component, and it is bootstrapped.
        /// </remarks>
        /// <returns>The <see cref="AbsoluteSaveProvider"/>'s <see cref="SaveControllerBase"/>  instance.</returns>
        public static ISaveController Absolute
        {
            get
            {
                // Return existing absolute instance if available
                if (absolute != null) return absolute;

                // Create the absolute SaveManager here

                // Return the newly created absolute instance
                return absolute;
            }
        }

        /// <summary>
        /// Retrieves the <see cref="GlobalSaveProvider"/>'s <see cref="SaveControllerBase"/> instance, creating one if it does not already exist.
        /// </summary>
        /// <remarks>
        /// This property checks for an existing <see cref="GlobalSaveProvider"/> instance. If none is found, it searches the scene for a <see cref="GlobalSaveProvider"/> component.
        /// If found, it bootstraps that instance. If no <see cref="GlobalSaveProvider"/> exists in the scene, a new GameObject is created with a <see cref="GlobalSaveProvider"/> component, and it is bootstrapped.
        /// </remarks>
        /// <returns>The <see cref="GlobalSaveProvider"/>'s <see cref="SaveControllerBase"/>  instance.</returns>
        public static ISaveController Global
        {
            get
            {
                // Return existing global instance if available
                if (global != null) return global;

                // Create the global SaveManager here

                // Return the newly created global instance
                return global;
            }
        }

        /// <summary>
        /// Gets the appropriate SaveController based on the provided SaveScope.
        /// </summary>
        /// <param name="scope">The scope to get the SaveController for.</param>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown if an unsupported SaveScope is provided.</exception>
        /// <returns>A SaveController corresponding to the provided scope.</returns>
        public static ISaveController ByScope(this SaveScope scope)
        {
            // Return the appropriate SaveController based on the provided scope
            return scope switch
            {
                // Get the SaveController for the specified scope
                SaveScope.Absolute => Absolute,
                SaveScope.Global => Global,

                // Should never happen due to enum constraints but throw an exception if an unsupported scope is provided
                _ => throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}")
            };
        }

        //public SaveManager CreateUnitySaveManager(string path) => new SaveManagerBuilder()
        //    .WithSerializer(new UnityJsonSerializer(true))
        //    .WithLayout(new SingleFileSaveLayout(new FileStorage(path, TestExtension)))
        //    .Build();

        //public SaveManager CreateNewtonsoftSaveManager(string path) => new SaveManagerBuilder()
        //    .WithSerializer(new NewtonsoftJsonSerializer(CreateNewtonsoftSettings()))
        //    .WithLayout(new SingleFileSaveLayout(new FileStorage(path, TestExtension)))
        //    .Build();

        /// <summary>
        /// Sets up this SaveProvider as the absolute instance by marking as absolute. Only one absolute instance can exist at a time.
        /// </summary>
        /// <param name="source">The source SaveController to configure as absolute.</param>
        /// <param name="profile">The profile data to use for the configuration.</param>
        /// <returns>True if the configuration was successful; otherwise, false.</returns>
        private static bool ConfigureAsAbsolute(ISaveController source)
        {
            // Check if already configured as absolute
            if (absolute == source)
            {
                // Already configured as absolute
                Debug.LogWarning("[Sanctuary]: SaveProvider.ConfigureAsAbsolute: Already configured as absolute");

                // Return true to indicate that the configuration was successful
                return true;
            }
            else if (absolute != null)
            {
                // Another absolute container already exists
                Debug.LogWarning("[Sanctuary]: SaveProvider.ConfigureAsAbsolute: Another SaveProvider is already configured as absolute");

                // Return false to indicate that the configuration was not successful
                return false;
            }
            else
            {
                // Configure as absolute
                absolute = source;

#if UNITY_EDITOR

                // Register the controller in the editor for debugging purposes
                RegisterController(source);

#endif

                // Return true to indicate that the configuration was successful
                return true;
            }
        }

        /// <summary>
        /// Sets up this SaveProvider as the global instance by marking as global and optionally making persistent across scene loads.
        /// </summary>
        /// <param name="dontDestroyOnLoad">The GameObject will persist across scene loads if true. Default is true.</param>
        private static bool ConfigureAsGlobal(ISaveController source)
        {
            // Check if already configured as global
            if (global == source)
            {
                // Already configured as global
                Debug.LogWarning("[Sanctuary]: SaveProvider.ConfigureAsGlobal: Already configured as global");

                // Return false to indicate that the configuration was not successful
                return false;
            }
            else if (global != null)
            {
                // Another global container already exists
                Debug.LogWarning("[Sanctuary]: SaveProvider.ConfigureAsGlobal: Another SaveProvider is already configured as global");

                // Return false to indicate that the configuration was not successful
                return false;
            }
            else
            {
                // Configure as global
                global = source;

#if UNITY_EDITOR

                // Register the controller in the editor for debugging purposes
                RegisterController(source);

#endif

                // Return true to indicate that the configuration was successful
                return true;
            }
        }

        /// <summary>
        /// Clears the SaveController instance for the specified SaveScope.
        /// </summary>
        /// <param name="scope">The scope to clear the SaveController for.</param>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown if an unsupported SaveScope is provided.</exception>
        public static void ClearByScope(SaveScope scope)
        {
#if UNITY_EDITOR

            // Remove the controller from the list of existing controllers in the editor for debugging purposes
            UnregisterController(scope.ByScope());

#endif

            switch (scope)
            {
                case SaveScope.Absolute:
                    absolute = null;
                    break;
                case SaveScope.Global:
                    global = null;
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Reset absolute instance
            absolute = null;

            // Reset global instance
            global = null;

#if UNITY_EDITOR

            // Remove dead references from the existing controllers list
            ExistingControllers.RemoveAll(reference => !reference.TryGetTarget(out _));

#endif
        }

#if UNITY_EDITOR

        /// <summary>
        /// A list of existing save controllers, used for debugging purposes.
        /// </summary>
        public static readonly List<System.WeakReference<ISaveController>> ExistingControllers = new();

        /// <summary>
        /// Registers a save controller in the editor for debugging purposes.
        /// </summary>
        /// <remarks>This method adds the controller to the list of existing controllers and sorts the list to keep the most recently added controllers at the top.</remarks>
        /// <param name="controller">The save controller to register.</param>
        public static void RegisterController(ISaveController controller)
        {
            // If the controller is null, do nothing
            if (controller == null) return;

            // Add the controller to the list of existing controllers
            ExistingControllers.Add(new System.WeakReference<ISaveController>(controller));

            // Sort the list to keep the most recently added controllers at the top
            ExistingControllers.Sort((a, b) =>
            {
                // Get the target controllers from the weak references
                a.TryGetTarget(out var controllerA);
                b.TryGetTarget(out var controllerB);

                // Compare the controllers based on their names
                return string.Compare(controllerA?.Name, controllerB?.Name, System.StringComparison.Ordinal);
            });
        }

        /// <summary>
        /// Unregisters a save controller from the editor for debugging purposes.
        /// </summary>
        /// <param name="controller">The save controller to unregister.</param>
        public static void UnregisterController(ISaveController controller)
        {
            // If the controller is null, do nothing
            if (controller == null) return;

            // Remove the controller from the list of existing controllers
            ExistingControllers.RemoveAll(reference => reference.TryGetTarget(out var target) && target == controller);
        }

        /// <summary>
        /// Clears all registered save controllers from the editor for debugging purposes.
        /// </summary>
        public static void ClearAllControllers() => ExistingControllers.Clear();
#endif
    }
}