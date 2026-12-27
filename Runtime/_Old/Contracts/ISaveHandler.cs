namespace Sanctuary.Core
{
    /// <summary>
    /// An interface with callbacks for saving and loading.
    /// </summary>
    /// <remarks>
    /// Objects implementing this interface should be registered with <see cref="SaveStoreRegistry"/>.
    /// It can be done manually, by adding the <see cref="SaveStoreDispatcher"/> component to the same game object, or by saving directly via <see cref="SaveStoreRegistry"/> methods.
    /// </remarks>
    [System.Obsolete("This interface needs work for the new save system. It will be replaced with a new contract once I've resolved the editor issues.")]
    public interface ISaveHandler 
    {
        /// <summary>
        /// The Unity object that is associated with this store. This can be used to identify the store in the Unity Editor or to access its properties and methods.
        /// </summary>
        public UnityEngine.Object Source { get; }

        /// <summary>
        /// Invoked before the data is saved to the memory.
        /// </summary>
        /// <param name="manager">The save mananger that provides context or state required for the save operation. Cannot be null.</param>
        [System.Obsolete("This method will be changed into a registration method that adds the handler to the save manager.")]
        void Save(SaveManager manager);

        /// <summary>
        /// Invoked after the data is loaded from the memory.
        /// </summary>
        /// <param name="manager">The save mananger that provides context or state required for the load operation. Cannot be null.</param>
        [System.Obsolete("This method will be changed into a unregistration method that removes the handler from the save manager.")]
        void Load(SaveManager manager);

        // Need to add OnBeforeSave and OnAfterLoad virtual methods to allow for pre- and post-processing of data during save and load operations.
    }
}
