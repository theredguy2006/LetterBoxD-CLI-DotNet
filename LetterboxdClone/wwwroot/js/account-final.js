// ==================== ACCOUNT.JS - FINAL WORKING VERSION ====================
console.log('🔥 ACCOUNT.JS FINAL VERSION LOADED');

document.addEventListener('DOMContentLoaded', function () {
    console.log('✅ DOM Content Loaded');

    // Load user data
    loadUserData();

    // Setup all event listeners
    setupEventListeners();
});

// ==================== LOAD USER DATA ====================
function loadUserData() {
    console.log('📡 Loading user data...');

    // Fetch account info
    fetch('/api/account-info/')
        .then(response => response.json())
        .then(data => {
            console.log('📡 Account data:', data);

            if (data.success) {
                // Update profile info
                document.getElementById('displayName').textContent = data.username;
                document.getElementById('displayEmail').textContent = data.email;
                document.getElementById('viewUsername').textContent = data.username;
                document.getElementById('viewEmail').textContent = data.email;

                // Update edit fields
                document.getElementById('editUsername').value = data.username;
                document.getElementById('editEmail').value = data.email;

                // Update profile picture
                if (data.pfp) {
                    document.getElementById('pfpImg').src = '/' + data.pfp + '?t=' + Date.now();
                }
            } else {
                alert('Failed to load user data: ' + (data.error || 'Unknown error'));
            }
        })
        .catch(error => {
            console.error('❌ Error loading user data:', error);
            alert('Error loading user data. Please refresh the page.');
        });

    // Fetch watched movies count
    fetch('/api/your-movies/')
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                const count = data.movies ? data.movies.length : 0;
                document.getElementById('statMovies').textContent = count;
            }
        })
        .catch(error => console.error('Error fetching watched movies:', error));

    // Fetch watchlist count
    fetch('/api/watchlist/')
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                const count = data.movies ? data.movies.length : 0;
                document.getElementById('statWatchlist').textContent = count;
            }
        })
        .catch(error => console.error('Error fetching watchlist:', error));
}

// ==================== SETUP EVENT LISTENERS ====================
function setupEventListeners() {
    console.log('🔧 Setting up event listeners...');

    // Avatar overlay click
    const avatarOverlay = document.getElementById('avatarOverlay');
    if (avatarOverlay) {
        avatarOverlay.addEventListener('click', function () {
            document.getElementById('pfpInput').click();
        });
    }

    // File input change
    const pfpInput = document.getElementById('pfpInput');
    if (pfpInput) {
        pfpInput.addEventListener('change', handleFileSelect);
    }

    // Upload button
    const uploadBtn = document.getElementById('uploadBtn');
    if (uploadBtn) {
        uploadBtn.addEventListener('click', uploadProfilePicture);
    }

    // Cancel upload button
    const cancelUploadBtn = document.getElementById('cancelUploadBtn');
    if (cancelUploadBtn) {
        cancelUploadBtn.addEventListener('click', cancelUpload);
    }

    // Edit button
    const editInfoBtn = document.getElementById('editInfoBtn');
    if (editInfoBtn) {
        editInfoBtn.addEventListener('click', function () {
            document.getElementById('viewMode').style.display = 'none';
            document.getElementById('editMode').style.display = 'block';
        });
    }

    // Cancel edit button
    const cancelEditBtn = document.getElementById('cancelEditBtn');
    if (cancelEditBtn) {
        cancelEditBtn.addEventListener('click', function () {
            document.getElementById('editMode').style.display = 'none';
            document.getElementById('viewMode').style.display = 'block';
            document.getElementById('passwordStrength').style.display = 'none';

            // Reset form values
            document.getElementById('editUsername').value = document.getElementById('viewUsername').textContent;
            document.getElementById('editEmail').value = document.getElementById('viewEmail').textContent;
            document.getElementById('editPassword').value = '';
        });
    }

    // Password strength checker
    const editPassword = document.getElementById('editPassword');
    if (editPassword) {
        editPassword.addEventListener('input', checkPasswordStrength);
    }

    // Account form submit
    const accountForm = document.getElementById('accountForm');
    if (accountForm) {
        accountForm.addEventListener('submit', handleFormSubmit);
    }

    // Delete account button
    const deleteAccountBtn = document.getElementById('deleteAccountBtn');
    if (deleteAccountBtn) {
        deleteAccountBtn.addEventListener('click', deleteAccount);
    }

    console.log('✅ Event listeners setup complete');
}

// ==================== PROFILE PICTURE HANDLING ====================
function handleFileSelect(e) {
    const file = e.target.files[0];
    if (!file) return;

    console.log('File selected:', file.name, file.type, file.size);

    // Validate file type
    const validTypes = ['image/jpeg', 'image/jpg', 'image/png', 'image/gif'];
    if (!validTypes.includes(file.type)) {
        alert('Please select a valid image file (JPEG, PNG, GIF).');
        e.target.value = '';
        return;
    }

    // Validate file size
    if (file.size > 5 * 1024 * 1024) {
        alert('File size must be less than 5MB.');
        e.target.value = '';
        return;
    }

    // Show filename and upload section
    document.getElementById('fileName').textContent = file.name;
    document.getElementById('uploadSection').style.display = 'block';

    // Preview image
    const reader = new FileReader();
    reader.onload = function (e) {
        document.getElementById('pfpImg').src = e.target.result;
    };
    reader.readAsDataURL(file);
}

function uploadProfilePicture() {
    const fileInput = document.getElementById('pfpInput');
    if (!fileInput.files.length) {
        alert('Please select an image file first.');
        return;
    }

    const formData = new FormData();
    formData.append('pfp', fileInput.files[0]);

    const uploadBtn = document.getElementById('uploadBtn');
    const originalText = uploadBtn.innerHTML;
    uploadBtn.disabled = true;
    uploadBtn.innerHTML = 'Uploading...';

    fetch('/api/account-info/pfp/', {
        method: 'POST',
        body: formData
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                alert('Profile picture updated successfully!');

                // Hide upload section
                document.getElementById('uploadSection').style.display = 'none';
                fileInput.value = '';
                document.getElementById('fileName').textContent = '';

                // Update image
                document.getElementById('pfpImg').src = '/' + data.pfp + '?t=' + Date.now();
            } else {
                alert(data.error || 'Failed to update profile picture.');
            }
        })
        .catch(error => {
            console.error('Upload error:', error);
            alert('Upload failed. Please try again.');
        })
        .finally(() => {
            uploadBtn.disabled = false;
            uploadBtn.innerHTML = originalText;
        });
}

function cancelUpload() {
    document.getElementById('uploadSection').style.display = 'none';
    document.getElementById('pfpInput').value = '';
    document.getElementById('fileName').textContent = '';

    // Reload original image
    loadUserData();
}

// ==================== PASSWORD STRENGTH ====================
function checkPasswordStrength() {
    const password = this.value;
    const strengthDiv = document.getElementById('passwordStrength');

    if (password.length === 0) {
        strengthDiv.style.display = 'none';
        return;
    }

    strengthDiv.style.display = 'block';

    let strength = 0;
    let feedback = '';

    // Length check
    if (password.length >= 8) strength += 25;
    else if (password.length >= 6) strength += 15;

    // Complexity checks
    if (/[A-Z]/.test(password)) strength += 25;
    if (/[a-z]/.test(password)) strength += 25;
    if (/[0-9]/.test(password)) strength += 15;
    if (/[^A-Za-z0-9]/.test(password)) strength += 10;

    // Determine color and feedback
    let color = '#ff4444';
    if (strength >= 80) {
        color = '#4caf50';
        feedback = 'Strong password';
    } else if (strength >= 60) {
        color = '#ff9800';
        feedback = 'Good password';
    } else if (strength >= 40) {
        color = '#ffc107';
        feedback = 'Fair password';
    } else {
        feedback = 'Weak password';
    }

    document.getElementById('strengthProgress').style.width = strength + '%';
    document.getElementById('strengthProgress').style.backgroundColor = color;
    document.getElementById('strengthText').textContent = feedback;
    document.getElementById('strengthText').style.color = color;
}

// ==================== FORM SUBMISSION ====================
function handleFormSubmit(e) {
    e.preventDefault();

    const username = document.getElementById('editUsername').value.trim();
    const email = document.getElementById('editEmail').value.trim();
    const password = document.getElementById('editPassword').value;

    // Validate
    if (!username || !email) {
        alert('Username and email are required.');
        return;
    }

    if (!isValidEmail(email)) {
        alert('Please enter a valid email address.');
        return;
    }

    const saveBtn = document.getElementById('saveBtn');
    const originalText = saveBtn.innerHTML;
    saveBtn.disabled = true;
    saveBtn.innerHTML = 'Saving...';

    const body = { username, email };
    if (password) body.password = password;

    fetch('/api/account-info/', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body)
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                alert('Account information updated successfully!');

                // Update display
                document.getElementById('displayName').textContent = username;
                document.getElementById('displayEmail').textContent = email;
                document.getElementById('viewUsername').textContent = username;
                document.getElementById('viewEmail').textContent = email;

                // Exit edit mode
                document.getElementById('editMode').style.display = 'none';
                document.getElementById('viewMode').style.display = 'block';
                document.getElementById('passwordStrength').style.display = 'none';
            } else {
                alert(data.error || 'Failed to update account info.');
            }
        })
        .catch(error => {
            console.error('Update error:', error);
            alert('Update failed. Please try again.');
        })
        .finally(() => {
            saveBtn.disabled = false;
            saveBtn.innerHTML = originalText;
        });
}

function isValidEmail(email) {
    const regex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return regex.test(email);
}

// ==================== DELETE ACCOUNT ====================
function deleteAccount() {
    if (!confirm('Are you sure you want to delete your account? This action CANNOT be undone!')) {
        return;
    }

    const password = prompt('Please enter your password to confirm deletion:');
    if (!password) return;

    fetch('/api/account/delete/', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ password })
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                alert(data.message);
                window.location.href = '/login';
            } else {
                alert(data.error || 'Failed to delete account.');
            }
        })
        .catch(error => {
            console.error('Delete error:', error);
            alert('Delete failed. Please try again.');
        });
}