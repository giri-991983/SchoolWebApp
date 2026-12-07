'use strict';

// Staff Details: filter staff by institution / access level / staff role, add and edit staff,
// manage their campuses and retry sign-in creation.

let staffFormValidation = null;
let staffDobPicker = null;

// ---------- Dropdown helpers ----------

function fillSelect($select, items, placeholder, placeholderValue) {
    let html = '<option value="' + (placeholderValue == null ? '' : placeholderValue) + '">' + staffEscape(placeholder) + '</option>';
    items.forEach(function (item) {
        html += '<option value="' + item.id + '"' + (item.prefix === null ? ' data-noprefix="1"' : '') + '>' +
            staffEscape(item.name) + (item.prefix === null ? ' (no code prefix)' : '') + '</option>';
    });
    $select.html(html);
}

function loadStaffRoleOptions(institutionId, userRoleId, $select, placeholder, placeholderValue) {
    if (!institutionId || !userRoleId || userRoleId === '0') {
        fillSelect($select, [], placeholder, placeholderValue);
        return $.Deferred().resolve().promise();
    }
    return $.get('/Staff/Index', { handler: 'StaffRoles', institutionId: institutionId, userRoleId: userRoleId })
        .done(function (roles) {
            fillSelect($select, roles, roles.length ? placeholder : 'No staff roles for this access level', placeholderValue);
        });
}

function loadCampusOptions(institutionId) {
    return $.get('/Staff/Index', { handler: 'Campuses', institutionId: institutionId })
        .done(function (campuses) {
            fillSelect($('#PayrollCampusID'), campuses.map(function (c) { return { id: c.id, name: c.name, prefix: '' }; }),
                campuses.length ? 'Select Campus' : 'No campuses for this institution');
        });
}

// ---------- Table ----------

function loadStaff() {
    const institutionId = $('#InstitutionID').val();
    if (!institutionId) {
        return;
    }

    $.get('/Staff/Index', {
        handler: 'Staff',
        institutionId: institutionId,
        userRoleId: $('#UserRoleID').val() || 0,
        staffRoleId: $('#StaffRoleID').val() || 0
    })
        .done(function (html) {
            $('#StaffTableContainer').html(html).show();
            initStaffDataTable('#StaffTable', {
                exportTitle: 'Staff Details - ' + $('#InstitutionID option:selected').text(),
                exportColumns: [0, 1, 2, 3, 4, 5, 6, 7],
                searchPlaceholder: 'Search Staff',
                emptyText: 'No records found',
                addText: 'Add Staff',
                onAdd: openAddStaff
            });
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load staff: ' + (xhr.responseText || xhr.statusText));
        });
}

// ---------- Add / edit ----------

function resetStaffForm() {
    document.getElementById('staffForm').reset();
    if (staffFormValidation) {
        staffFormValidation.resetForm(true);
    }
    if (staffDobPicker) {
        staffDobPicker.clear();
    }
    $('#StaffID').val(0);
    $('#FormStaffRoleID').html('<option value="">Select Staff Role</option>');
    $('#StaffInstitutionID').val($('#InstitutionID').val());
    $('#StaffInstitutionName').text($('#InstitutionID option:selected').text());
}

function openAddStaff() {
    const institutionId = $('#InstitutionID').val();
    if (!institutionId) {
        staffAlert('warning', 'Select an institution', 'Please select an institution before adding staff.');
        return;
    }

    resetStaffForm();
    $('#staffModalLabel').text('Add Staff');
    $('#StaffCodePreview').text('Generated on save');
    $('#StaffActiveWrap').addClass('d-none');
    $('#StaffSaveBtn').text('Add Staff');

    const level = $('#UserRoleID').val();
    const requests = [loadCampusOptions(institutionId)];
    if (level && level !== '0') {
        $('#FormUserRoleID').val(level);
        requests.push(loadStaffRoleOptions(institutionId, level, $('#FormStaffRoleID'), 'Select Staff Role').done(function () {
            const role = $('#StaffRoleID').val();
            if (role && role !== '0') {
                $('#FormStaffRoleID').val(role);
            }
        }));
    }

    $.when.apply($, requests).always(function () {
        bootstrap.Modal.getOrCreateInstance(document.getElementById('staffModal')).show();
    });
}

function editStaff(id) {
    $.get('/Staff/Index', { handler: 'StaffMember', id: id })
        .done(function (response) {
            if (!response.success) {
                staffAlert('warning', 'Not found', response.message);
                return;
            }
            const s = response.staff;
            resetStaffForm();
            $('#staffModalLabel').text('Edit Staff');
            $('#StaffSaveBtn').text('Save Changes');
            $('#StaffActiveWrap').removeClass('d-none');
            $('#StaffID').val(s.staffID);
            $('#StaffInstitutionID').val(s.institutionID);
            $('#StaffCodePreview').text(s.staffCode + (s.hasLogin ? '' : '  (no sign-in yet)'));

            $.when(
                loadCampusOptions(s.institutionID),
                loadStaffRoleOptions(s.institutionID, s.userRoleID, $('#FormStaffRoleID'), 'Select Staff Role')
            ).always(function () {
                $('#FormUserRoleID').val(s.userRoleID);
                $('#FormStaffRoleID').val(s.staffRoleID);
                $('#PayrollCampusID').val(s.payrollCampusID);
                $('#FirstName').val(s.firstName);
                $('#MiddleName').val(s.middleName);
                $('#LastName').val(s.lastName);
                $('#Gender').val(s.gender);
                if (staffDobPicker && s.dob) {
                    staffDobPicker.setDate(s.dob, false);
                } else {
                    $('#DOB').val(s.dob || '');
                }
                $('#MobileNo').val(s.mobileNo);
                $('#EmailID').val(s.emailID);
                $('#StaffReferenceCode').val(s.staffReferenceCode);
                $('#Qualification').val(s.qualification);
                $('#NoOfYearsExperience').val(s.noOfYearsExperience);
                $('#Address').val(s.address);
                $('#StaffIsActive').prop('checked', s.isActive);
                bootstrap.Modal.getOrCreateInstance(document.getElementById('staffModal')).show();
            });
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load the staff member: ' + (xhr.responseText || xhr.statusText));
        });
}

function saveStaff() {
    const isEdit = $('#StaffID').val() !== '0';
    const $btn = $('#StaffSaveBtn').prop('disabled', true);

    $.ajax({
        url: '/Staff/Index?handler=' + (isEdit ? 'EditStaff' : 'AddStaff'),
        type: 'POST',
        data: $('#staffForm').serialize(),
        headers: { RequestVerificationToken: staffToken() },
        success: function (response) {
            if (!response.success) {
                staffAlert('warning', 'Not saved', response.message);
                return;
            }
            bootstrap.Modal.getOrCreateInstance(document.getElementById('staffModal')).hide();
            loadStaff();
            if (isEdit) {
                staffToast(response.message);
            } else {
                Swal.fire({
                    icon: response.loginCreated ? 'success' : 'warning',
                    title: response.loginCreated ? 'Staff added' : 'Staff added, sign-in pending',
                    text: response.message,
                    customClass: { confirmButton: 'btn btn-primary waves-effect waves-light' },
                    buttonsStyling: false
                });
            }
        },
        error: function (xhr) {
            staffAlert('error', 'Error', 'Failed to save: ' + (xhr.responseText || xhr.statusText));
        },
        complete: function () {
            $btn.prop('disabled', false);
        }
    });
}

function createStaffLogin(staffId) {
    const name = $('.staff-name-' + staffId).text();
    Swal.fire({
        title: 'Create sign-in',
        html: 'Create a sign-in for <strong>' + staffEscape(name) + '</strong>? Their username and first password will be their staff code.',
        icon: 'question',
        showCancelButton: true,
        confirmButtonText: 'Create',
        customClass: { confirmButton: 'btn btn-primary me-3', cancelButton: 'btn btn-label-secondary' },
        buttonsStyling: false
    }).then(function (result) {
        if (!result.isConfirmed) {
            return;
        }
        $.ajax({
            url: '/Staff/Index?handler=CreateLogin',
            type: 'POST',
            data: { staffId: staffId },
            headers: { RequestVerificationToken: staffToken() },
            success: function (response) {
                staffAlert(response.success ? 'success' : 'warning', response.success ? 'Sign-in created' : 'Not created', response.message);
                if (response.success) {
                    loadStaff();
                }
            },
            error: function (xhr) {
                staffAlert('error', 'Error', 'Failed: ' + (xhr.responseText || xhr.statusText));
            }
        });
    });
}

// ---------- Campuses ----------

function manageStaffCampuses(staffId) {
    $.get('/Staff/Index', { handler: 'StaffCampuses', staffId: staffId })
        .done(function (response) {
            if (!response.success) {
                staffAlert('warning', 'Not found', response.message);
                return;
            }
            $('#CampusStaffID').val(staffId);
            $('#staffCampusModalStaff').text(response.staff.staffCode + ' · ' + response.staff.fullName);
            if (!response.campuses.length) {
                $('#staffCampusList').html('<p class="text-muted mb-0">This institution has no campuses yet.</p>');
            } else {
                $('#staffCampusList').html(response.campuses.map(function (c) {
                    return '<label class="form-check border rounded-3 px-4 py-3 m-0 d-flex align-items-center gap-3">' +
                        '<input class="form-check-input m-0 staff-campus" type="checkbox" value="' + c.id + '"' + (c.assigned ? ' checked' : '') + ' />' +
                        '<span class="flex-grow-1">' + staffEscape(c.name) + '</span>' +
                        (c.payroll ? '<span class="badge bg-label-primary">Payroll</span>' : '') +
                        '</label>';
                }).join(''));
            }
            bootstrap.Modal.getOrCreateInstance(document.getElementById('staffCampusModal')).show();
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load campuses: ' + (xhr.responseText || xhr.statusText));
        });
}

function saveStaffCampuses() {
    const campusIds = $('.staff-campus:checked').map(function () { return this.value; }).get();
    if (!campusIds.length) {
        staffAlert('warning', 'Select a campus', 'Please select at least one campus.');
        return;
    }

    $.ajax({
        url: '/Staff/Index?handler=SaveCampuses',
        type: 'POST',
        data: $.param({ staffId: $('#CampusStaffID').val(), campusIds: campusIds }, true),
        headers: { RequestVerificationToken: staffToken() },
        success: function (response) {
            if (response.success) {
                bootstrap.Modal.getOrCreateInstance(document.getElementById('staffCampusModal')).hide();
                staffToast(response.message);
            } else {
                staffAlert('warning', 'Not saved', response.message);
            }
        },
        error: function (xhr) {
            staffAlert('error', 'Error', 'Failed to save campuses: ' + (xhr.responseText || xhr.statusText));
        }
    });
}

// ---------- Wire up ----------

$(function () {
    staffFilterValidation(document.getElementById('staffFilterForm'), {
        InstitutionID: { validators: { notEmpty: { message: 'Please select an institution.' } } }
    }, loadStaff);

    // Filter: staff roles depend on institution + access level.
    function refreshFilterRoles() {
        const institutionId = $('#InstitutionID').val();
        const level = $('#UserRoleID').val();
        $('#StaffTableContainer').empty();
        $('#StaffRoleID').prop('disabled', !institutionId || !level || level === '0');
        loadStaffRoleOptions(institutionId, level, $('#StaffRoleID'), 'All staff roles', 0);
    }
    $('#InstitutionID, #UserRoleID').on('change', refreshFilterRoles);
    $('#StaffRoleID').on('change', function () { $('#StaffTableContainer').empty(); });

    // Form: staff roles depend on the chosen access level.
    $('#FormUserRoleID').on('change', function () {
        loadStaffRoleOptions($('#StaffInstitutionID').val(), this.value, $('#FormStaffRoleID'), 'Select Staff Role');
        if (staffFormValidation) {
            staffFormValidation.resetField('Staff.StaffRoleID', false);
        }
    });

    if (window.flatpickr) {
        staffDobPicker = flatpickr('#DOB', {
            dateFormat: 'Y-m-d',
            altInput: true,
            altFormat: 'd M Y',
            maxDate: 'today',
            allowInput: true,
            onChange: function () {
                if (staffFormValidation) {
                    staffFormValidation.revalidateField('Staff.DOB');
                }
            }
        });
    }

    staffFormValidation = FormValidation.formValidation(document.getElementById('staffForm'), {
        fields: {
            'Staff.UserRoleID': { validators: { notEmpty: { message: 'Please select an access level.' } } },
            'Staff.StaffRoleID': {
                validators: {
                    notEmpty: { message: 'Please select a staff role.' },
                    callback: {
                        message: 'This role has no staff code prefix. Set it under Staff Code Settings first.',
                        callback: function (input) {
                            // Only new staff need a prefix; existing staff keep their code.
                            if ($('#StaffID').val() !== '0' || !input.value) {
                                return true;
                            }
                            return !$('#FormStaffRoleID option:selected').data('noprefix');
                        }
                    }
                }
            },
            'Staff.FirstName': {
                validators: {
                    notEmpty: { message: 'Please enter first name.' },
                    stringLength: { max: 100, message: 'First name must not exceed 100 characters.' }
                }
            },
            'Staff.MiddleName': {
                validators: { stringLength: { max: 100, message: 'Middle name must not exceed 100 characters.' } }
            },
            'Staff.LastName': {
                validators: {
                    notEmpty: { message: 'Please enter last name.' },
                    stringLength: { max: 100, message: 'Last name must not exceed 100 characters.' }
                }
            },
            'Staff.Gender': { validators: { notEmpty: { message: 'Please select gender.' } } },
            'Staff.DOB': {
                validators: {
                    notEmpty: { message: 'Please select date of birth.' },
                    date: { format: 'YYYY-MM-DD', message: 'Enter a valid date of birth.' }
                }
            },
            'Staff.PayrollCampusID': { validators: { notEmpty: { message: 'Please select a payroll campus.' } } },
            'Staff.MobileNo': {
                validators: {
                    stringLength: { max: 50, message: 'Mobile number must not exceed 50 characters.' },
                    regexp: { regexp: /^[0-9\s\-+()]*$/, message: 'Invalid mobile number format.' }
                }
            },
            'Staff.EmailID': {
                validators: {
                    notEmpty: { message: 'Please enter an email.' },
                    stringLength: { max: 200, message: 'Email must not exceed 200 characters.' },
                    emailAddress: { message: 'Invalid email format.' }
                }
            },
            'Staff.StaffReferenceCode': {
                validators: { stringLength: { max: 50, message: 'Reference code must not exceed 50 characters.' } }
            },
            'Staff.Qualification': {
                validators: { stringLength: { max: 200, message: 'Qualification must not exceed 200 characters.' } }
            },
            'Staff.NoOfYearsExperience': {
                validators: {
                    numeric: { message: 'Experience must be a number.' },
                    between: { min: 0, max: 80, message: 'Experience must be between 0 and 80 years.' }
                }
            },
            'Staff.Address': {
                validators: { stringLength: { max: 500, message: 'Address must not exceed 500 characters.' } }
            }
        },
        plugins: {
            trigger: new FormValidation.plugins.Trigger(),
            bootstrap5: new FormValidation.plugins.Bootstrap5({ eleValidClass: '', eleInvalidClass: 'is-invalid', rowSelector: '.form-floating' }),
            submitButton: new FormValidation.plugins.SubmitButton(),
            autoFocus: new FormValidation.plugins.AutoFocus()
        }
    }).on('core.form.valid', saveStaff);
});
