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