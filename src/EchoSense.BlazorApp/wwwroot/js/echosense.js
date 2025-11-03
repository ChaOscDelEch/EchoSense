// EchoSense Custom JavaScript

// Suppress Blazor unload event deprecation warnings
window.addEventListener('DOMContentLoaded', function() {
    // Override console.warn to filter out specific Blazor warnings
    const originalWarn = console.warn;
    console.warn = function(...args) {
        const message = args.join(' ');
        
        // Filter out the Blazor unload event deprecation warning
        if (message.includes('Unload event listeners are deprecated') || 
            message.includes('blazor.web.js')) {
            return; // Don't show this warning
        }
        
        // Show all other warnings
        originalWarn.apply(console, args);
    };
});

// Ensure Bootstrap dropdowns work properly with Blazor
window.initializeBootstrap = function() {
    // Re-initialize Bootstrap components after Blazor renders
    if (typeof bootstrap !== 'undefined') {
        // Initialize dropdowns
        const dropdownElements = document.querySelectorAll('[data-bs-toggle="dropdown"]');
        dropdownElements.forEach(function(element) {
            if (!bootstrap.Dropdown.getInstance(element)) {
                new bootstrap.Dropdown(element);
            }
        });
        
        // Initialize navbar collapse
        const collapseElements = document.querySelectorAll('[data-bs-toggle="collapse"]');
        collapseElements.forEach(function(element) {
            if (!bootstrap.Collapse.getInstance(element)) {
                new bootstrap.Collapse(element, {
                    toggle: false
                });
            }
        });
    }
};

// Initialize on page load
document.addEventListener('DOMContentLoaded', function() {
    window.initializeBootstrap();
});

// Re-initialize after Blazor updates
if (typeof Blazor !== 'undefined') {
    Blazor.addEventListener('enhancedload', function() {
        window.initializeBootstrap();
    });
}

// Safe file input trigger function
window.triggerFileInput = function(element) {
    if (element && typeof element.click === 'function') {
        element.click();
    }
};