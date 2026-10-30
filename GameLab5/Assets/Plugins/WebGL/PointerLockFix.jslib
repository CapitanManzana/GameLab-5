mergeInto(LibraryManager.library, {
    InstallSafePointerLockPatch: function () {
        if (typeof HTMLCanvasElement === 'undefined' || typeof document === 'undefined') {
            return;
        }
        if (window.__safePointerLockInstalled) {
            return;
        }
        window.__safePointerLockInstalled = true;

        var origRequestPointerLock = HTMLCanvasElement.prototype.requestPointerLock;
        if (typeof origRequestPointerLock === 'function') {
            HTMLCanvasElement.prototype.requestPointerLock = function () {
                try {
                    if (document.pointerLockElement === this) {
                        return;
                    }
                    var result = origRequestPointerLock.apply(this, arguments);
                    if (result && typeof result.catch === 'function') {
                        result.catch(function (err) {
                            // Suppress InUseAttributeError / SecurityError promises in modern browsers
                        });
                    }
                    return result;
                } catch (e) {
                    // Suppress synchronous InUseAttributeError: Pointer is already locked
                }
            };
        }

        if (typeof document.exitPointerLock === 'function') {
            var origExitPointerLock = document.exitPointerLock;
            document.exitPointerLock = function () {
                try {
                    if (!document.pointerLockElement) {
                        return;
                    }
                    return origExitPointerLock.apply(this, arguments);
                } catch (e) {
                    // Suppress exitPointerLock errors
                }
            };
        }
    }
});
