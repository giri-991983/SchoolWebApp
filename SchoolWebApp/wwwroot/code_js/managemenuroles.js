'use strict';

// Menu access: list which access levels see which menus, assign menus to an access level, remove access.

function loadMenuRoles() {
    $.get('/Menus/Roles', {
        handler: 'Assignments',
        userRoleId: $('#FilterUserRoleID').val() || 0,
        moduleId: $('#FilterModuleID').val() || 0
    })
        .done(function (html) {
            $('#MenuRolesContainer').html(html);
            initStaffDataTable('#MenuRoleTable', {
                order: [[0, 'asc'], [1, 'asc'], [2, 'asc']],
                exportTitle: 'Menu Access',
                exportColumns: [0, 1, 2, 3, 4, 5],
                searchPlaceholder: 'Search Menu',
                emptyText: 'No menu access yet. Use Assign Menus to add some.',
                addText: 'Assign Menus',
                onAdd: openAssignMenus
            });
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load menu access: ' + (xhr.responseText || xhr.statusText));
        });
}

function loadAvailableMenus() {
    const $list = $('#AssignMenuList');
    const userRoleId = $('#AssignUserRoleID').val();
    $('#AssignSelectAll').prop('checked', false);
    if (!userRoleId) {
        $list.html('<small class="text-muted">Select an access level to see the menus it doesn\'t have yet.</small>');
        return;
    }

    $.get('/Menus/Roles', { handler: 'AvailableMenus', userRoleId: userRoleId, moduleId: $('#AssignModuleID').val() || 0 })
        .done(function (response) {
            if (!response.menus.length) {
                $list.html('<small class="text-muted">This access level already has every menu here.</small>');
                return;
            }
            let html = '';
            let lastHeading = null;
            response.menus.forEach(function (m) {
                const heading = [m.moduleName, m.groupName].filter(Boolean).join(' / ');
                if (heading !== lastHeading) {
                    html += '<div class="text-muted small mt-2 mb-1">' + staffEscape(heading || 'No group') + '</div>';
                    lastHeading = heading;
                }
                const id = 'AssignMenu' + m.webMenuID;
                html += '<div class="form-check">' +
                    '<input class="form-check-input assign-menu" type="checkbox" name="webMenuIds" value="' + m.webMenuID + '" id="' + id + '" />' +
                    '<label class="form-check-label" for="' + id + '">' + staffEscape(m.pageTitle) +
                    (m.isActive ? '' : ' <span class="badge bg-label-secondary ms-1">Inactive</span>') +
                    '</label></div>';
            });
            $list.html(html);
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load menus: ' + (xhr.responseText || xhr.statusText));
        });
}

function openAssignMenus() {
    document.getElementById('menuRoleForm').reset();
    // Start with the filter's choices, if any.
    const level = $('#FilterUserRoleID').val();
    if (level && level !== '0') {
        $('#AssignUserRoleID').val(level);
    }
    $('#AssignModuleID').val($('#FilterModuleID').val() || 0);
    loadAvailableMenus();
    bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('menuRoleOffcanvas')).show();
}

function saveMenuRoles(e) {
    e.preventDefault();
    if (!$('#AssignUserRoleID').val()) {
        staffAlert('warning', 'Not saved', 'Please select an access level.');
        return;
    }
    if (!$('.assign-menu:checked').length) {
        staffAlert('warning', 'Not saved', 'Please select at least one menu.');
        return;
    }

    $.ajax({
        url: '/Menus/Roles?handler=Save',
        type: 'POST',
        data: $('#menuRoleForm').serialize(),
        headers: { RequestVerificationToken: staffToken() },
        success: function (response) {
            if (response.success) {
                bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('menuRoleOffcanvas')).hide();
                staffToast(response.message);
                loadMenuRoles();
            } else {
                staffAlert('warning', 'Not saved', response.message);
            }
        },
        error: function (xhr) {
            staffAlert('error', 'Error', 'Failed to save: ' + (xhr.responseText || xhr.statusText));
        }
    });
}

function removeMenuRole(id) {
    Swal.fire({
        title: 'Remove access?',
        text: 'This access level will no longer see this menu.',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonText: 'Remove',
        customClass: { confirmButton: 'btn btn-danger me-3', cancelButton: 'btn btn-outline-secondary' },
        buttonsStyling: false
    }).then(function (result) {
        if (!result.isConfirmed) {
            return;
        }
        $.ajax({
            url: '/Menus/Roles?handler=Remove',
            type: 'POST',
            data: { id: id },
            headers: { RequestVerificationToken: staffToken() },
            success: function (response) {
                if (response.success) {
                    staffToast(response.message);
                    loadMenuRoles();
                } else {
                    staffAlert('warning', 'Not removed', response.message);
                }
            },
            error: function (xhr) {
                staffAlert('error', 'Error', 'Failed to remove: ' + (xhr.responseText || xhr.statusText));
            }
        });
    });
}

$(function () {
    loadMenuRoles();

    $('#menuRoleFilterForm').on('submit', function (e) {
        e.preventDefault();
        loadMenuRoles();
    });
    $('#menuRoleForm').on('submit', saveMenuRoles);
    $('#AssignUserRoleID, #AssignModuleID').on('change', loadAvailableMenus);
    $('#AssignSelectAll').on('change', function () {
        $('.assign-menu').prop('checked', this.checked);
    });
});
