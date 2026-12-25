import {type LotProps, type ValidateResult} from "../interfaces/LotInterface.ts"

const emailPattern =
    /^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$/;

export const decimalRegex = /^[\d.,]$/;

export function isEmail(value: string): boolean {
    return emailPattern.test(value.trim());
}

function isBlank(value: string | null): boolean {
    return value === null || value.trim() === '';
}

function priceError(value: number | null, message: string): string | null {
    if (value === null || Number.isNaN(value) || value <= 0) {
        return message;
    }

    return null;
}

export function ValidateLotRequest(request: LotProps): ValidateResult | null {
    const result: ValidateResult = {
        nameError: isBlank(request.name) ? 'Укажите название' : null,
        descriptionError: isBlank(request.description) ? 'Укажите описание' : null,
        categoryIdError: isBlank(request.categoryId) ? 'Выберите категорию' : null,
        startPriceError: priceError(request.startPrice, 'Укажите стартовую цену'),
        buyoutError: priceError(request.buyoutPrice, 'Укажите цену выкупа'),
        minStepError: priceError(request.minStep, 'Укажите минимальный шаг ставки'),
        endAtError: request.endAt === null || Number.isNaN(request.endAt.getTime())
            ? 'Укажите дату окончания торгов'
            : request.endAt.getTime() <= Date.now()
                ? 'Дата окончания торгов должна быть в будущем'
                : null,
        coverError: null,
        imagesError: null,
    };

    if (result.startPriceError === null
        && result.buyoutError === null
        && request.buyoutPrice !== null
        && request.startPrice !== null
        && request.buyoutPrice < request.startPrice) {
        result.buyoutError = 'Цена выкупа не может быть меньше стартовой цены';
    }

    const hasError = Object.values(result).some(error => error !== null);
    return hasError ? result : null;
}

const allowedImageTypes = new Set(['image/jpeg', 'image/png', 'image/webp']);
const allowedImageExtensions = ['.jpg', '.jpeg', '.png', '.webp'];
const maxImageBytes = 5 * 1024 * 1024;
const maxImagesPerLot = 10;

export interface ImageValidateResult {
    coverError: string | null;
    imagesError: string | null;
}

export function isAllowedImage(file: File): boolean {
    if (allowedImageTypes.has(file.type)) {
        return true;
    }

    if (file.type !== '') {
        return false;
    }

    const name = file.name.toLowerCase();
    return allowedImageExtensions.some(extension => name.endsWith(extension));
}

function imageFileError(file: File): string | null {
    if (!isAllowedImage(file)) {
        return 'Можно загружать только изображения JPEG, PNG и WebP';
    }

    if (file.size <= 0 || file.size > maxImageBytes) {
        return 'Размер изображения должен быть больше 0 и не больше 5 МБ';
    }

    return null;
}

export function ValidateLotImages(
    cover: File | null,
    images: File[],
    requireCover: boolean,
): ImageValidateResult | null {
    let coverError: string | null = null;
    let imagesError: string | null = null;

    if (requireCover && cover === null) {
        coverError = 'Загрузите обложку';
    } else if (cover !== null) {
        coverError = imageFileError(cover);
    }

    if (images.length > 0 && cover === null) {
        imagesError = 'Сначала загрузите обложку';
    } else if (images.length > 0) {
        const invalid = images.map(imageFileError).find(error => error !== null) ?? null;
        imagesError = invalid;
    }

    const total = (cover === null ? 0 : 1) + images.length;
    if (imagesError === null && total > maxImagesPerLot) {
        imagesError = `У лота может быть не больше ${maxImagesPerLot} изображений`;
    }

    if (coverError === null && imagesError === null) {
        return null;
    }

    return { coverError, imagesError };
}