/**
 * Cookies de primera parte (mismo origen que la app Blazor).
 * Valores largos se codifican en Base64 y se trocean (límite ~4KB por cookie).
 */
(function () {
    const maxB64Chunk = 3200;

    function secureFlag() {
        return window.location.protocol === 'https:' ? '; Secure' : '';
    }

    function utf8ToB64(str) {
        return btoa(unescape(encodeURIComponent(str)));
    }

    function b64ToUtf8(b64) {
        return decodeURIComponent(escape(atob(b64)));
    }

    function setPair(encodedName, rawValuePart, days) {
        let exp = '';
        if (days != null && days > 0) {
            const d = new Date();
            d.setTime(d.getTime() + days * 864e5);
            exp = '; expires=' + d.toUTCString();
        }
        document.cookie = encodedName + '=' + encodeURIComponent(rawValuePart) + exp + '; path=/; SameSite=Lax' + secureFlag();
    }

    function getValue(encodedName) {
        const key = encodedName + '=';
        const parts = document.cookie.split(';');
        for (let i = 0; i < parts.length; i++) {
            let c = parts[i].trim();
            if (c.indexOf(key) === 0) return decodeURIComponent(c.substring(key.length));
        }
        return null;
    }

    function erasePair(encodedName) {
        document.cookie = encodedName + '=; Max-Age=0; path=/; SameSite=Lax' + secureFlag();
    }

    function encodedKey(key) {
        return encodeURIComponent(key);
    }

    function eraseChunked(baseKey) {
        const ek = encodedKey(baseKey);
        const n = getValue(encodedKey(baseKey + '__n'));
        erasePair(encodedKey(baseKey + '__n'));
        if (n) {
            const num = parseInt(n, 10) || 0;
            for (let i = 0; i < num; i++) erasePair(encodedKey(baseKey + '__' + i));
        }
        erasePair(ek);
    }

    window.drrAuthCookies = {
        set: function (key, value, days) {
            if (value === null || value === undefined || value === '') {
                this.remove(key);
                return;
            }
            eraseChunked(key);
            const b64 = utf8ToB64(value);
            const ek = encodedKey(key);
            if (b64.length <= maxB64Chunk) {
                setPair(ek, value, days);
                return;
            }
            const chunks = [];
            for (let i = 0; i < b64.length; i += maxB64Chunk)
                chunks.push(b64.slice(i, i + maxB64Chunk));
            setPair(encodedKey(key + '__n'), String(chunks.length), days);
            for (let i = 0; i < chunks.length; i++)
                setPair(encodedKey(key + '__' + i), chunks[i], days);
        },

        get: function (key) {
            const n = getValue(encodedKey(key + '__n'));
            if (!n) {
                return getValue(encodedKey(key));
            }
            const num = parseInt(n, 10);
            if (!num || num < 1) return null;
            let b64 = '';
            for (let i = 0; i < num; i++) {
                const part = getValue(encodedKey(key + '__' + i));
                if (part === null) return null;
                b64 += part;
            }
            try {
                return b64ToUtf8(b64);
            } catch {
                return null;
            }
        },

        remove: function (key) {
            eraseChunked(key);
        }
    };
})();
