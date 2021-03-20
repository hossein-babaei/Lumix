$(document).click(function (e) {
    if (!$(e.target).hasClass('search-input') && !$(e.target).hasClass('search-container') && !$(e.target).hasClass('search-result')) {
        $('.search-container').fadeOut(150);
    }
});
$(document).ready(function () {
    $('.search-input').on('keyup', function () {
        clearTimeout($(this).data('timer'));
        var value = $(this).val();
        var len = value.length;
        if (len < 3) {
            $('.search-container').fadeOut(150);
        } else {
            $(this).data('timer', setTimeout(function () {
                var preloader = '<div class="uk-text-center uk-padding-small"><span class="uk-margin-small-right" uk-spinner="ratio: 3"></span></div>';
                $('.search-container').html(preloader);
                $('.search-container').fadeIn(150);
                $.ajax({
                    type: 'POST',
                    url: '/ajax-search',
                    data: 'keyword=' + value,
                    dataType: 'json',
                    success: function (r) {
                        setTimeout(function () {
                            if (r.count == 0) {
                                $('.search-container > div').html('<p class="uk-margin-remove uk-text-danger">کالایی با کلمه کلیدی <span class="uk-text-bold uk-text-secondary">' + value + '</span> یافت نشد.</p>');
                            } else {
                                $('.search-container').html('<div class="uk-padding-small uk-overflow-auto search-result"><div class="uk-grid-small uk-child-width-1-1" uk-grid><div><h5 class="uk-h6 uk-text-center uk-text-bold uk-text-success uk-heading-divider">تعداد کالای یافت شده: <span class="uk-text-bold blue-color">' + r.productCount + '</span> عدد</h5></div></div></div>');
                                $.each(r.products, function (i, v) {
                                    $('.search-container > div > div').append('<a href="/product/' + v.code + '" class="uk-display-block"><div class="uk-grid-small uk-grid-match uk-flex-middle" uk-grid><div class="uk-width-auto uk-text-center">' +
                                        '<img width="90" src="/img/product/' + v.id + '/sm-' + v.picture + '" /></div>' +
                                        '<div class="uk-width-expand md"><p>' + v.title + '</p><span class="sm uk-text-truncate">' + v.description + '</span></div></div></a>');
                                });
                            }
                        }, 800);
                    }
                });
                console.log($('.search-input').data('timer'));
            }, 1300));
        }
    });
});

UIkit.util.on('#search-full', 'show', function () {
    $('#search-full .input-border').addClass('active');
});

UIkit.util.on('#search-full', 'hide', function () {
    $('#search-full .input-border').removeClass('active');
});