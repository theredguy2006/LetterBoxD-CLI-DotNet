console.log('✅ Account.js loaded');

document.addEventListener('DOMContentLoaded', function () {
    console.log('✅ DOM ready');
    loadUserData();
    setupEventListeners();
});

function loadUserData() {
    fetch('/api/account-info/')
        .then(r => r.json())
        .then(data => {
            if (data.success) {
                document.getElementById('displayName').textContent = data.username;
                document.getElementById('displayEmail').textContent = data.email;
                document.getElementById('viewUsername').textContent = data.username;
                document.getElementById('viewEmail').textContent = data.email;
                document.getElementById('editUsername').value = data.username;
                document.getElementById('editEmail').value = data.email;
            }
        });

    fetch('/api/your-movies/')
        .then(r => r.json())
        .then(data => {
            if (data.success) {
                document.getElementById('statMovies').textContent = data.movies?.length || 0;
            }
        });

    fetch('/api/watchlist/')
        .then(r => r.json())
        .then(data => {
            if (data.success) {
                document.getElementById('statWatchlist').textContent = data.movies?.length || 0;
            }
        });
}

function setupEventListeners() {
    // Profile picture - show in progress message
    document.getElementById('avatarOverlay').onclick = function () {
        alert('🔧 Profile picture upload feature is currently in development. Please check back later!');
    };

    document.getElementById('pfpInput').onchange = function (e) {
        // Clear the file input since feature is disabled
        this.value = '';
    };

    document.getElementById('uploadBtn').onclick = function () {
        alert('🔧 Profile picture upload feature is currently in development. Please check back later!');
    };

    document.getElementById('cancelUploadBtn').onclick = function () {
        document.getElementById('uploadSection').style.display = 'none';
        document.getElementById('pfpInput').value = '';
        document.getElementById('fileName').textContent = '';
    };

    // Edit info button
    document.getElementById('editInfoBtn').onclick = function () {
        document.getElementById('viewMode').style.display = 'none';
        document.getElementById('editMode').style.display = 'block';
    };

    document.getElementById('cancelEditBtn').onclick = function () {
        document.getElementById('editMode').style.display = 'none';
        document.getElementById('viewMode').style.display = 'block';
        document.getElementById('editPassword').value = '';
    };

    // Save account changes
    document.getElementById('accountForm').onsubmit = function (e) {
        e.preventDefault();

        const username = document.getElementById('editUsername').value.trim();
        const email = document.getElementById('editEmail').value.trim();
        const password = document.getElementById('editPassword').value;

        if (!username || !email) {
            alert('Username and email are required');
            return;
        }

        const btn = document.getElementById('saveBtn');
        btn.disabled = true;
        btn.textContent = 'Saving...';

        const body = { username, email };
        if (password) body.password = password;

        fetch('/api/account-info/', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(body)
        })
            .then(r => r.json())
            .then(data => {
                if (data.success) {
                    alert('Account updated!');
                    document.getElementById('viewMode').style.display = 'block';
                    document.getElementById('editMode').style.display = 'none';

                    // Update displayed values
                    document.getElementById('displayName').textContent = username;
                    document.getElementById('displayEmail').textContent = email;
                    document.getElementById('viewUsername').textContent = username;
                    document.getElementById('viewEmail').textContent = email;

                    document.getElementById('editPassword').value = '';
                } else {
                    alert(data.error || 'Update failed');
                }
            })
            .catch(() => alert('Update failed'))
            .finally(() => {
                btn.disabled = false;
                btn.textContent = 'Save Changes';
            });
    };

    // Delete account
    document.getElementById('deleteAccountBtn').onclick = function () {
        if (!confirm('⚠️ Are you sure you want to delete your account? This action CANNOT be undone!')) return;

        const password = prompt('Enter your password to confirm deletion:');
        if (!password) return;

        fetch('/api/account/delete/', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ password })
        })
            .then(r => r.json())
            .then(data => {
                if (data.success) {
                    alert(data.message);
                    window.location.href = '/login';
                } else {
                    alert(data.error || 'Delete failed');
                }
            })
            .catch(() => alert('Delete failed'));
    };
}