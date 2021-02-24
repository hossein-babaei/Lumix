new Swiper('#main-slider', {
    spaceBetween: 0,
    effect: 'fade',
    preloadImages: false,
    loop: true,
    autoplay: {
        delay: 5000,
        disableOnInteraction: true,
    },
    pagination: {
        el: '#main-slider .swiper-pagination',
        clickable: true
    },
    navigation: {
        nextEl: '#main-slider .hb-swiper-prev',
        prevEl: '#main-slider .hb-swiper-next',
    }
});