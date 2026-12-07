'use strict';

// Manage Staff Roles: list roles for an institution (optionally one access level), add and edit them.

let staffRoleFormValidation = null;

function loadStaffRoles() {
    const institutionId = $('#InstitutionID').val();
    if (!institutionId) {
        return;
    }

    $.get('/Staff/Roles', { handler: 'Roles', institutionId: institutionId, userRoleId: $('#UserRoleID').val() || 0 })
        .done(function (html) {
            $('#StaffRolesContainer').html(html).show();
            initStaffDataTable('#StaffRoleTable', {
                exportTitle: 'Staff Roles',
                exportColumns: [0, 1, 2, 3, 4, 5],
                searchPlaceholder: 'Search Role',
                emptyText: 'No staff roles yet. Use Add Staff Role to create one.',
                addText: 'Add Staff Role',
                onAdd: openAddStaffRole
            });
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load staff roles: ' + (xhr.responseText || xhr.statusText));
        });
}

function resetStaffRoleForm() {
    const form = document.getElementById('staffRoleForm');
    form.reset();
    if (staffRoleFormValidation) {
        staffRoleFormValidation.resetForm(true);
    }
    $('#RoleInstitutionID').val($('#InstitutionID').val());
    $('#RoleInstitutionName').text($('#InstitutionID option:selected').text());
}

function openAddStaffRole() {
    resetStaffRoleForm();
    $('#RoleStaffRoleID').val(0);
    // Start with the access level chosen in the filter, if any.
    const level = $('#UserRoleID').val();
    if (level && level !== '0') {
        $('#RoleUserRoleID').val(level);
    }
    $('#RoleActiveWrap').addClass('d-none');
    $('#staffRoleOffcanvasLabel').text('Add Staff Role');
    bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('staffRoleOffcanvas')).show();
}

function editStaffRole(id) {
    $.get('/Staff/Roles', { handler: 'Role', id: id })
        .done(function (response) {
            if (!response.success) {
                staffAlert('warning', 'Not found', response.message);
                return;
            }
            resetStaffRoleForm();
            const role = response.role;
            $('#RoleStaffRoleID').val(role.staffRoleID);
            $('#RoleUserRoleID').val(role.userRoleID);
            $('#RoleName').val(role.roleName);
            $('#RoleIsActive').prop('checked', role.isActive);
            $('#RoleActiveWrap').removeClass('d-none');
            $('#staffRoleOffcanvasLabel').text('Edit Staff Role');
            bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('staffRoleOffcanvas')).show();
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load the staff role: ' + (xhr.responseText || xhr.statusText));
        });
}

function saveStaffRole() {
    const $form = $('#staffRoleForm');
    let data = $form.serialize();
    if ($('#RoleStaffRoleID').val() !== '0' && !$('#RoleIsActive').is(':checked')) {
        data += '&isActive=false';
    }

    $.ajax({
        url: '/Staff/Roles?handler=Save',
        type: 'POST',
        data: data,
        headers: { RequestVerificationToken: staffToken() },
        success: function (response) {
            if (response.success) {
                bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('staffRoleOffcanvas')).hide();
                staffToast(response.message);
                loadStaffRoles();
            } else {
                staffAlert('warning', 'Not saved', response.message);
            }
        },
        error: function (xhr) {
            staffAlert('error', 'Error', 'Failed to save: ' + (xhr.responseText || xhr.statusText));
        }
    });
}

$(function () {
    staffFilterValidation(document.getElementById('staffRoleFilterForm'), {
        InstitutionID: { validators: { notEmpty: { message: 'Please select an institution.' } } }
    }, loadStaffRoles);

    $('#InstitutionID, #UserRoleID').on('change', function () {
        $('#StaffRolesContainer').empty();
    });

    staffRoleFormValidation = FormValidation.formValidation(document.getElementById('staffRoleForm'), {
        fields: {
            userRoleId: { validators: { notEmpty: { message: 'Please select an access level.' } } },
            roleName: {
                validators: {
                    notEmpty: { message: 'Please enter a role name.' },
                    stringLength: { max: 100, message: 'Role name must not exceed 100 characters.' }
                }
            }
        },
        plugins: {
            trigger: new FormValidation.plugins.Trigger(),
            bootstrap5: new FormValidation.plugins.Bootstrap5({ eleValidClass: '', eleInvalidClass: 'is-invalid', rowSelector: '.form-floating' }),
            submitButton: new FormValidation.plugins.SubmitButton(),
            autoFocus: new FormValidation.plugins.AutoFocus()
        }
    }).on('core.form.valid', saveStaffRole);
});
