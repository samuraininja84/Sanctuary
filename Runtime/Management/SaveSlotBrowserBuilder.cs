using System;
using Sanctuary.Core;

namespace Sanctuary
{
    /// <summary>
    /// Configures and creates a SaveSlotBrowser.
    /// </summary>
    /// <remarks>Specify the storage and slot key mapper before building the browser.</remarks>
    public sealed class SaveSlotBrowserBuilder
    {
        private IStorage _storage;
        private ISlotKeyMapper _mapper;

        public SaveSlotBrowserBuilder WithStorage(IStorage storage)
        {
            _storage = storage;
            return this;
        }

        public SaveSlotBrowserBuilder WithMapper(ISlotKeyMapper mapper)
        {
            _mapper = mapper;
            return this;
        }

        public SaveSlotBrowser Build()
        {
            if (_storage == null) throw new InvalidOperationException("A storage is required; call WithStorage before Build.");
            if (_mapper == null) throw new InvalidOperationException("A mapper is required; call WithMapper before Build.");
            return new SaveSlotBrowser(_storage, _mapper);
        }
    }
}