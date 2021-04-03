var pageSize = window.innerWidth;
var lines = 10;
if (pageSize > 1200) {
    lines = 4;
} else if (pageSize > 960 && pageSize < 1200) {
    lines = 2;
} else if (pageSize < 960 && pageSize > 640) {
    lines = 3;
}
$('.details .desc').each(function (i, e) {
    $clamp(e, { clamp: lines });
});
$(window).resize(function () {
    pageSize = window.innerWidth;
    lines = 10;
    if (pageSize > 1200) {
        lines = 4;
    } else if (pageSize > 960 && pageSize < 1200) {
        lines = 2;
    } else if (pageSize < 960 && pageSize > 640) {
        lines = 3;
    }
    $('.details .desc').each(function (i, e) {
        $clamp(e, { clamp: lines });
    });
});
function changePage() {
    var url = '/search?q=' + $('#route-hidden').val() + '&' + $('.catalog-sort').serialize();
    window.location.href = url;
}
$('.catalog-sort .btn').on('click', function () {
    var value = $(this).data('val');
    $(this).parent().find('input').val(value);
    $('.catalog-sort .btn').removeClass('active');
    $(this).addClass('active');
    changePage();
});