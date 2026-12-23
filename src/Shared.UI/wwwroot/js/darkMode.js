// Path=/ gilt für Host und alle Module, da sie hinter demselben Proxy liegen.
export function save(isDarkMode) {
    document.cookie = `darkMode=${isDarkMode}; path=/; max-age=31536000; samesite=lax`;
}
